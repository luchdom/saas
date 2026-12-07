namespace SaaS.Modules.Tenants.ProvisionPosShop;

public interface IPosShopProvisioner
{
    Task<ProvisionPosShopResult> ProvisionAsync(ProvisionPosShopOptions options, string correlationId,
        CancellationToken cancellationToken);
}
