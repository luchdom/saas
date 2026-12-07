namespace SaaS.Modules.Catalog.Data.Entities;

public sealed class CatalogItemEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Type { get; set; } = CatalogItemType.Product.ToString();
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? DisplayAmount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string? ImageUrl { get; set; }
    public string? Metadata { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsActive { get; set; } = true;
    public string SearchText { get; set; } = string.Empty;
    public string SearchName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public Guid? TaxRateId { get; set; }
    public CatalogTaxRateEntity? TaxRate { get; set; }
    public string? Brand { get; set; }
    public int? StockQuantity { get; set; }
    public int? DurationMinutes { get; set; }
    public string? Icon { get; set; }
    public string? TileColor { get; set; }
    public long Version { get; set; } = 1;
}
