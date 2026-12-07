using Ardalis.Result;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.GetPosShop;

namespace SaaS.Behavioral.Tests;

public sealed class GetPosShopTests
{
    [Fact]
    public async Task Reads_only_the_authorized_membership_tenant_and_maps_missing_shop_to_not_found()
    {
        var tenantId = Guid.NewGuid();
        var shop = new PosShop(tenantId, Guid.NewGuid(), "São Paulo", Guid.NewGuid(), "Register 1", true);
        var access = new TenantAccess(Result<TenantAccessContext>.Success(Context(tenantId, MembershipRole.Member)));
        var reader = new ShopReader(shop);
        var handler = new GetPosShopHandler(access, reader);

        var result = await handler.Handle(new GetPosShopQuery(), CancellationToken.None);
        Assert.Equal(shop, result.Value);
        Assert.Equal(tenantId, reader.Requested);
        Assert.Equal(TenantAccessRequirement.Read, access.Requirement);

        var unconfigured = new GetPosShopHandler(access, new ShopReader(null));
        Assert.Equal(ResultStatus.NotFound,
            (await unconfigured.Handle(new GetPosShopQuery(), CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Platform_only_actor_and_denied_tenant_do_not_query_shop_settings()
    {
        var reader = new ShopReader(null);
        var noMembership = new TenantAccess(Result<TenantAccessContext>.Success(Context(Guid.NewGuid(), null)));
        var noMembershipResult = await new GetPosShopHandler(noMembership, reader)
            .Handle(new GetPosShopQuery(), CancellationToken.None);
        var denied = new TenantAccess(Result<TenantAccessContext>.Forbidden());
        var deniedResult = await new GetPosShopHandler(denied, reader)
            .Handle(new GetPosShopQuery(), CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, noMembershipResult.Status);
        Assert.Equal(ResultStatus.Forbidden, deniedResult.Status);
        Assert.Null(reader.Requested);
    }

    private static TenantAccessContext Context(Guid tenantId, MembershipRole? membership) =>
        new(tenantId, "Shop", "shop", TenantStatus.Active, "example-user", PlatformRole.User,
            membership, TenantResolutionSource.Header);

    private sealed class ShopReader(PosShop? result) : IPosShopReader
    {
        public Guid? Requested { get; private set; }

        public Task<PosShop?> GetAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            Requested = tenantId;
            return Task.FromResult(result);
        }
    }

    private sealed class TenantAccess(Result<TenantAccessContext> result) : ITenantAccessService
    {
        public TenantAccessRequirement? Requirement { get; private set; }

        public Task<Result<TenantAccessContext>> GetRequiredAsync(TenantAccessRequirement requirement,
            CancellationToken cancellationToken)
        {
            Requirement = requirement;
            return Task.FromResult(result);
        }
    }
}
