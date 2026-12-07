namespace SaaS.Modules.Tenants.Data.Entities;

public sealed class PosShopEntity
{
    public Guid TenantId { get; set; }
    public Guid LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public Guid RegisterId { get; set; }
    public string RegisterName { get; set; } = string.Empty;
    public bool PricesIncludeTax { get; set; }
    public string InitialOwnerUserId { get; set; } = string.Empty;
}
