using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Behavioral.Tests;

public sealed class TenantAccessServiceTests
{
    [Fact]
    public async Task GetRequiredAsync_Should_Return_Context_When_User_Belongs_To_Active_Tenant()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor("dev-user-001", Infrastructure.Authentication.PlatformRole.User),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(
                new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow)),
            new FakeMembershipRepository(
                new Membership(Guid.NewGuid(), tenantId, "dev-user-001", MembershipRole.Owner,
                    MembershipStatus.Active, DateTime.UtcNow, DateTime.UtcNow, 1)));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Write, CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal(Infrastructure.Authentication.PlatformRole.User, result.Value.PlatformRole);
        Assert.Equal(MembershipRole.Owner, result.Value.TenantRole);
    }

    [Fact]
    public async Task GetRequiredAsync_Should_Return_Forbidden_When_User_Does_Not_Belong_To_Tenant()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor("dev-user-001", Infrastructure.Authentication.PlatformRole.User),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(
                new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow)),
            new FakeMembershipRepository(null));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Write, CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task GetRequiredAsync_Should_Return_Unauthorized_When_Current_User_Is_Missing()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor(null, Infrastructure.Authentication.PlatformRole.User),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(
                new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow)),
            new FakeMembershipRepository(null));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Read, CancellationToken.None);

        Assert.Equal(ResultStatus.Unauthorized, result.Status);
    }

    [Fact]
    public async Task GetRequiredAsync_Should_Return_NotFound_When_Tenant_Is_Missing()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor("admin-user", Infrastructure.Authentication.PlatformRole.Admin),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(null),
            new FakeMembershipRepository(null));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Read, CancellationToken.None);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task GetRequiredAsync_Should_Return_Forbidden_When_Tenant_Is_Inactive()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor("admin-user", Infrastructure.Authentication.PlatformRole.Admin),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(
                new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Inactive, DateTime.UtcNow, DateTime.UtcNow)),
            new FakeMembershipRepository(null));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Read, CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task GetRequiredAsync_Should_Allow_Support_Read_Without_Membership()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor("support-user", Infrastructure.Authentication.PlatformRole.Support),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(
                new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow)),
            new FakeMembershipRepository(null));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Read, CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(Infrastructure.Authentication.PlatformRole.Support, result.Value.PlatformRole);
        Assert.Null(result.Value.TenantRole);
    }

    [Fact]
    public async Task GetRequiredAsync_Should_Forbid_Support_Write_Without_Membership()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor("support-user", Infrastructure.Authentication.PlatformRole.Support),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(
                new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow)),
            new FakeMembershipRepository(null));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Write, CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task GetRequiredAsync_Should_Allow_Admin_Write_Without_Membership()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor("admin-user", Infrastructure.Authentication.PlatformRole.Admin),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(
                new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow)),
            new FakeMembershipRepository(null));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Write, CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(Infrastructure.Authentication.PlatformRole.Admin, result.Value.PlatformRole);
        Assert.Null(result.Value.TenantRole);
    }

    [Fact]
    public async Task GetRequiredAsync_Should_Allow_Admin_Read_Without_Membership()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var service = new TenantAccessService(
            new FakeTenantContextAccessor(Result<Guid>.Success(tenantId)),
            new FakePlatformAccessAccessor("admin-user", Infrastructure.Authentication.PlatformRole.Admin),
            new Infrastructure.Authentication.PlatformAuthorizationService(),
            new FakeTenantRepository(
                new Tenant(tenantId, "Example Retail", "example-retail", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow)),
            new FakeMembershipRepository(null));

        var result = await service.GetRequiredAsync(TenantAccessRequirement.Read, CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(Infrastructure.Authentication.PlatformRole.Admin, result.Value.PlatformRole);
        Assert.Null(result.Value.TenantRole);
    }

    private sealed class FakeTenantContextAccessor(Result<Guid> result) : ITenantContextAccessor
    {
        public Result<Guid> GetRequiredTenantId() => result;
    }

    private sealed class FakePlatformAccessAccessor(string? userId, Infrastructure.Authentication.PlatformRole role) : IPlatformAccessAccessor
    {
        public PlatformAccessContext? Current => string.IsNullOrWhiteSpace(userId)
            ? null
            : new PlatformAccessContext(userId, role);
    }

    private sealed class FakeTenantRepository(Tenant? tenant) : ITenantRepository
    {
        public Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            return Task.FromResult(tenant?.Id == tenantId ? tenant : null);
        }

        public Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            return Task.FromResult(tenant?.Slug == slug ? tenant : null);
        }

        public Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<Tenant> results = tenant is not null ? [tenant] : [];
            return Task.FromResult(results);
        }

    }

    private sealed class FakeMembershipRepository(Membership? membership) : IMembershipRepository
    {
        public Task<Membership?> GetAsync(Guid tenantId, string userId, CancellationToken cancellationToken)
        {
            return Task.FromResult(
                membership is not null && membership.TenantId == tenantId && membership.UserId == userId
                    ? membership
                    : null);
        }

        public Task<IReadOnlyList<Membership>> ListForUserAsync(string userId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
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
