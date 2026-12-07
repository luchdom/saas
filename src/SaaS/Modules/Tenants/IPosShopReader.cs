namespace SaaS.Modules.Tenants;

public interface IPosShopReader
{
    Task<PosShop?> GetAsync(Guid tenantId, CancellationToken cancellationToken);
}
