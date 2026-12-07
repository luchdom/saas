namespace SaaS.Modules.Tenants;

public sealed record PosShop(
    Guid TenantId,
    Guid LocationId,
    string LocationName,
    Guid RegisterId,
    string RegisterName,
    bool PricesIncludeTax);
