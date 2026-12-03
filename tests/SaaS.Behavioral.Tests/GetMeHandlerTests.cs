using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.GetMe;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Behavioral.Tests;

public sealed class GetMeHandlerTests
{
    [Fact]
    public async Task Handle_Should_Return_Current_User_Profile()
    {
        var membership = new Membership(
            Guid.NewGuid(),
            Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"),
            "dev-user-001",
            MembershipRole.Owner,
            MembershipStatus.Active,
            DateTime.UtcNow,
            DateTime.UtcNow,
            1);
        var handler = new GetMeHandler(
            new FakeCurrentUserAccessor("dev-user-001", "Test Person"),
            new FakePlatformAccessAccessor("dev-user-001", Infrastructure.Authentication.PlatformRole.Support),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeAccountReader(Account("dev-user-001", "Test Person", PlatformRole.Support)),
            new FakeTenantRepository(membership),
            new FakeMembershipRepository(membership));

        var result = await handler.Handle(new GetMeQuery(), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal("dev-user-001", result.Value.UserId);
        Assert.Equal("Test Person", result.Value.AccountDisplayName);
        Assert.Equal("dev-user-001", result.Value.ActorUserId);
        Assert.Equal("dev-user-001", result.Value.EffectiveUserId);
        Assert.False(result.Value.IsAssisted);
        Assert.Equal(Infrastructure.Authentication.PlatformRole.Support, result.Value.Permissions.Role);
        Assert.True(result.Value.Permissions.CanReadAcrossTenants);
        Assert.Single(result.Value.Memberships);
    }

    [Fact]
    public async Task Handle_Should_Return_Unauthorized_When_Current_User_Is_Missing()
    {
        var handler = new GetMeHandler(
            new FakeCurrentUserAccessor(null, null),
            new FakePlatformAccessAccessor(null, Infrastructure.Authentication.PlatformRole.User),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeAccountReader(),
            new FakeTenantRepository(),
            new FakeMembershipRepository());

        var result = await handler.Handle(new GetMeQuery(), CancellationToken.None);

        Assert.Equal(ResultStatus.Unauthorized, result.Status);
    }

    [Fact]
    public async Task Handle_Should_Keep_Actor_And_Effective_Identity_Separate()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var sessionId = Guid.Parse("81fb9aec-e321-4f75-8bf0-e4efc27efef1");
        var membership = new Membership(
            Guid.NewGuid(),
            tenantId,
            "target-user",
            MembershipRole.Admin,
            MembershipStatus.Active,
            DateTime.UtcNow,
            DateTime.UtcNow,
            1);
        var context = new PlatformAccessContext(
            "support-user",
            "target-user",
            PlatformRole.Support,
            PlatformRole.User,
            sessionId,
            tenantId);
        var handler = new GetMeHandler(
            new FakeCurrentUserAccessor("support-user", "Support Person"),
            new FakePlatformAccessAccessor(context),
            new PlatformAuthorizationService(),
            new FakeAccountReader(
                Account("support-user", "Support Person", PlatformRole.Support),
                Account("target-user", "Target Person", PlatformRole.User)),
            new FakeTenantRepository(membership),
            new FakeMembershipRepository(membership));

        var result = await handler.Handle(new GetMeQuery(), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal("target-user", result.Value.UserId);
        Assert.Equal("Target Person", result.Value.AccountDisplayName);
        Assert.Equal("support-user", result.Value.ActorUserId);
        Assert.Equal("Support Person", result.Value.ActorAccountDisplayName);
        Assert.Equal("target-user", result.Value.EffectiveUserId);
        Assert.True(result.Value.IsAssisted);
        Assert.Equal(sessionId, result.Value.AssistedAccessSessionId);
        Assert.Single(result.Value.Memberships);
    }

    [Fact]
    public async Task Handle_Should_Preserve_Ordinary_Development_Identity_Without_An_Auth_Row()
    {
        var handler = new GetMeHandler(
            new FakeCurrentUserAccessor("dev-user-001", "Development user"),
            new FakePlatformAccessAccessor("dev-user-001", PlatformRole.Admin),
            new PlatformAuthorizationService(),
            new FakeAccountReader(),
            new FakeTenantRepository(),
            new FakeMembershipRepository());

        var result = await handler.Handle(new GetMeQuery(), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal("dev-user-001", result.Value.UserId);
        Assert.Equal("Development user", result.Value.AccountDisplayName);
        Assert.Equal(PlatformRole.Admin, result.Value.ActorRole);
        Assert.Equal(PlatformRole.Admin, result.Value.EffectiveRole);
        Assert.False(result.Value.IsAssisted);
    }

    private static AuthAccountAccess Account(string userId, string displayName, PlatformRole role) =>
        new(new AuthUser(userId, $"{userId}@example.test", displayName, AuthAccountStatus.Active, null), role);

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

    private sealed class FakePlatformAccessAccessor : IPlatformAccessAccessor
    {
        public FakePlatformAccessAccessor(string? userId, PlatformRole role)
        {
            Current = string.IsNullOrWhiteSpace(userId) ? null : new PlatformAccessContext(userId, role);
        }

        public FakePlatformAccessAccessor(PlatformAccessContext current)
        {
            Current = current;
        }

        public PlatformAccessContext? Current { get; }
    }

    private sealed class FakeCurrentUserAccessor(string? userId, string? displayName) : ICurrentUserAccessor
    {
        public string? UserId => userId;
        public string? DisplayName => displayName;
    }

    private sealed class FakeTenantRepository(params Membership[] memberships) : ITenantRepository
    {
        public Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            return Task.FromResult(memberships.Any(membership => membership.TenantId == tenantId)
                ? new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Active,
                    DateTime.UtcNow, DateTime.UtcNow)
                : null);
        }

        public Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            return Task.FromResult<Tenant?>(null);
        }

        public Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<Tenant> results = [];
            return Task.FromResult(results);
        }

    }

    private sealed class FakeMembershipRepository(params Membership[] memberships) : IMembershipRepository
    {
        public Task<Membership?> GetAsync(Guid tenantId, string userId, CancellationToken cancellationToken)
        {
            return Task.FromResult(memberships.SingleOrDefault(membership =>
                membership.TenantId == tenantId && membership.UserId == userId));
        }

        public Task<IReadOnlyList<Membership>> ListForUserAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Membership>>(
                memberships.Where(membership => membership.UserId == userId).ToList());
        public Task<IReadOnlyList<string>> ListUserIdsAsync(Guid tenantId, MembershipStatus status, int limit,
            CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<MembershipPage> ListAsync(Guid tenantId, MembershipStatus status,
            IReadOnlyCollection<string>? accountUserIds, int page, int pageSize,
            CancellationToken cancellationToken) => throw new NotSupportedException();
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
