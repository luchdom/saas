namespace SaaS.Modules.Catalog;

/// <summary>A catalog entry and its configured price before location pricing is applied.</summary>
public sealed record CatalogItem(
    Guid Id,
    Guid TenantId,
    CatalogItemType Type,
    string Name,
    string? Description,
    decimal? DisplayAmount,
    string Currency,
    string? ImageUrl,
    string? Metadata,
    bool IsAvailable,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public Guid? TaxRateId { get; init; }
    public decimal? TaxRate { get; init; }
    public decimal? PayablePrice { get; init; }
    public string? Brand { get; init; }
    public int? StockQuantity { get; init; }
    public int? DurationMinutes { get; init; }
    public string? Icon { get; init; }
    public string? TileColor { get; init; }
    public long Version { get; init; } = 1;
}
