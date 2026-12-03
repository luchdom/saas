using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.GetCurrentTenant;

namespace SaaS.Behavioral.Tests;

public sealed class GetCurrentTenantHandlerTests
{
    [Fact]
    public async Task Handle_Should_Return_Current_Tenant_Context()
    {
        var context = new TenantAccessContext(
            Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"),
            "Example Retail",
            "example-retail",
            TenantStatus.Active,
            "dev-user-001",
            Infrastructure.Authentication.PlatformRole.User,
            MembershipRole.Owner,
            TenantResolutionSource.Header);
        var handler = new GetCurrentTenantHandler(new FakeTenantAccessService(context));

        var result = await handler.Handle(new GetCurrentTenantQuery(), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(context.TenantId, result.Value.TenantId);
        Assert.Equal(context.TenantRole, result.Value.TenantRole);
    }

    private sealed class FakeTenantAccessService(TenantAccessContext context) : ITenantAccessService
    {
        public Task<Result<TenantAccessContext>> GetRequiredAsync(TenantAccessRequirement requirement, CancellationToken cancellationToken)
        {
            return Task.FromResult(Result<TenantAccessContext>.Success(context));
        }
    }
}
