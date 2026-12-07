namespace SaaS.Modules.Tenants.ProvisionPosShop;

public sealed record ProvisionPosShopResult(string Status, PosShop? Shop = null)
{
    public int ExitCode => Status switch
    {
        "created" or "already_configured" => 0,
        "invalid_configuration" => 2,
        _ => 1
    };
}
