using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.GetAdminTenants;

namespace SaaS.Behavioral.Tests;

public sealed class GetAdminTenantsHandlerTests
{
    [Fact]
    public async Task Handle_Should_Return_Tenants_For_Support()
    {
        var handler = new GetAdminTenantsHandler(
            new FakePlatformAccessAccessor("support-user", PlatformRole.Support),
            new PlatformAuthorizationService(),
            new FakeTenantRepository(CreateTenants()));

        var result = await handler.Handle(new GetAdminTenantsQuery(), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(2, result.Value.Count);
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_For_User()
    {
        var handler = new GetAdminTenantsHandler(
            new FakePlatformAccessAccessor("member-user", PlatformRole.User),
            new PlatformAuthorizationService(),
            new FakeTenantRepository(CreateTenants()));

        var result = await handler.Handle(new GetAdminTenantsQuery(), CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
    }

    private static IReadOnlyList<Tenant> CreateTenants()
    {
        return
        [
            new Tenant(Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"), "Example Retail", "example-retail", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow),
            new Tenant(Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202"), "Starter Demo", "starter-demo", TenantStatus.Active, DateTime.UtcNow, DateTime.UtcNow)
        ];
    }

    private sealed class FakePlatformAccessAccessor(string? userId, PlatformRole role) : IPlatformAccessAccessor
    {
        public PlatformAccessContext? Current => string.IsNullOrWhiteSpace(userId)
            ? null
            : new PlatformAccessContext(userId, role);
    }

    private sealed class FakeTenantRepository(IReadOnlyList<Tenant> tenants) : ITenantRepository
    {
        public Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            return Task.FromResult(tenants.SingleOrDefault(tenant => tenant.Id == tenantId));
        }

        public Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            return Task.FromResult(tenants.SingleOrDefault(tenant => tenant.Slug == slug));
        }

        public Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(tenants);
        }

    }
}
