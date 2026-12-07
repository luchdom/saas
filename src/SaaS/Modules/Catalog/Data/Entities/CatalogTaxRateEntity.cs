namespace SaaS.Modules.Catalog.Data.Entities;

public sealed class CatalogTaxRateEntity
{
    public Guid TenantId { get; set; }
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public decimal Rate { get; set; }
}
