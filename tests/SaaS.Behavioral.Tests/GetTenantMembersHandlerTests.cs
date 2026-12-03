using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Auth;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.ListMemberships;
using SaaS.Modules.Tenants;
using SaaS.Shared.Persistence;

namespace SaaS.Behavioral.Tests;

public sealed class ListMembershipsHandlerTests
{
    private static readonly Guid TenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");

    [Fact]
    public async Task Handle_Should_Return_Members_For_Support()
    {
        var handler = CreateHandler("support-user", PlatformRole.Support, CreateMemberships());

        var result = await handler.Handle(Query(), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(2, result.Value.Items.Count);
    }

    [Fact]
    public async Task Handle_Should_Return_Members_For_Tenant_Owner()
    {
        var handler = CreateHandler("owner-user", PlatformRole.User, CreateMemberships());

        var result = await handler.Handle(Query(), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(2, result.Value.Items.Count);
    }

    [Fact]
    public async Task Handle_Should_Reject_Tenant_Member()
    {
        var handler = CreateHandler("member-user", PlatformRole.User, CreateMemberships());

        var result = await handler.Handle(Query(), CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
    }

    private static ListMembershipsQuery Query() =>
        new(TenantId, 1, 25, null, MembershipStatus.Active);

    private static ListMembershipsHandler CreateHandler(
        string userId,
        PlatformRole role,
        IReadOnlyList<Membership> memberships)
    {
        var accounts = memberships
            .Select(membership => Account(membership.UserId, PlatformRole.User))
            .Append(Account(userId, role))
            .DistinctBy(account => account.User.Id)
            .ToArray();
        return new ListMembershipsHandler(
            new FakeTenantContextAccessor(),
            new FakePlatformAccessAccessor(userId, role),
            new PlatformAuthorizationService(),
            new FakeAccountReader(accounts),
            new FakeMembershipAccountReader(),
            new FakeMembershipRepository(memberships),
            new FakeTenantRepository(
                new Tenant(TenantId, "Example Retail", "example-retail", TenantStatus.Active,
                    DateTime.UtcNow, DateTime.UtcNow)),
            TimeProvider.System);
    }

    private static AuthAccountAccess Account(string userId, PlatformRole role) =>
        new(new AuthUser(userId, $"{userId}@example.test", userId, AuthAccountStatus.Active, null), role);

    private static IReadOnlyList<Membership> CreateMemberships()
    {
        var now = DateTime.UtcNow;
        return
        [
            new Membership(Guid.NewGuid(), TenantId, "owner-user", MembershipRole.Owner,
                MembershipStatus.Active, now, now, 1),
            new Membership(Guid.NewGuid(), TenantId, "member-user", MembershipRole.Member,
                MembershipStatus.Active, now, now, 1)
        ];
    }

    private sealed class FakeTenantContextAccessor : ITenantContextAccessor
    {
        public Result<Guid> GetRequiredTenantId() => Result<Guid>.Success(TenantId);
    }

    private sealed class FakePlatformAccessAccessor(string? userId, PlatformRole role) : IPlatformAccessAccessor
    {
        public PlatformAccessContext? Current => string.IsNullOrWhiteSpace(userId)
            ? null
            : new PlatformAccessContext(userId, role);
    }

    private sealed class FakeAccountReader(params AuthAccountAccess[] accounts) : IAuthAccountReader
    {
        public Task<AuthAccountAccess?> GetByIdAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult(accounts.SingleOrDefault(account => account.User.Id == userId));

        public Task<IReadOnlyList<AuthAccountAccess>> ListByIdsAsync(
            IReadOnlyCollection<string> userIds,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AuthAccountAccess>>(
                accounts.Where(account => userIds.Contains(account.User.Id)).ToList());
    }

    private sealed class FakeMembershipAccountReader : IMembershipAccountReader
    {
        public Task LockAuthorityAsync(SharedRelationalTransaction transaction,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<MembershipAccount?> GetByIdAsync(string userId, SharedRelationalTransaction transaction,
            bool lockForShare, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<MembershipAccount?> GetByEmailAsync(string email, SharedRelationalTransaction transaction,
            bool lockForShare, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<MembershipAccountSearchResult> SearchUserIdsAsync(IReadOnlyCollection<string> tenantUserIds,
            string search, int limit, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FakeTenantRepository(Tenant tenant) : ITenantRepository
    {
        public Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken) =>
            Task.FromResult(tenant.Id == tenantId ? tenant : null);
        public Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
            Task.FromResult(tenant.Slug == slug ? tenant : null);
        public Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Tenant>>([tenant]);
    }

    private sealed class FakeMembershipRepository(IReadOnlyList<Membership> memberships) : IMembershipRepository
    {
        public Task<Membership?> GetAsync(Guid tenantId, string userId, CancellationToken cancellationToken) =>
            Task.FromResult(memberships.SingleOrDefault(membership =>
                membership.TenantId == tenantId && membership.UserId == userId));

        public Task<IReadOnlyList<Membership>> ListForUserAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Membership>>(
                memberships.Where(membership => membership.UserId == userId).ToList());

        public Task<IReadOnlyList<string>> ListUserIdsAsync(Guid tenantId, MembershipStatus status, int limit,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>(memberships
                .Where(membership => membership.TenantId == tenantId && membership.Status == status)
                .Take(limit)
                .Select(membership => membership.UserId)
                .ToList());

        public Task<MembershipPage> ListAsync(Guid tenantId, MembershipStatus status,
            IReadOnlyCollection<string>? accountUserIds, int page, int pageSize,
            CancellationToken cancellationToken)
        {
            var matches = memberships.Where(membership =>
                    membership.TenantId == tenantId && membership.Status == status &&
                    (accountUserIds is null || accountUserIds.Contains(membership.UserId)))
                .ToList();
            return Task.FromResult(new MembershipPage(
                matches.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                page,
                pageSize,
                matches.Count));
        }

        public Task<Result<Membership>> AddAsync(AddMembershipMutation mutation,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Result<Membership>> ChangeRoleAsync(ChangeMembershipRoleMutation mutation,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Result<Membership>> DeactivateAsync(DeactivateMembershipMutation mutation,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task WriteDeniedAuditAsync(MembershipOperation operation, Guid tenantId, MembershipActor actor,
            string reasonCode, Guid? membershipId, string? targetUserId, MembershipRole? oldRole,
            MembershipRole? newRole, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
