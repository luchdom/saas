namespace SaaS.Modules.Catalog;

public abstract record CatalogItemRequest
{
    public string? Type { get; init; }
    public string? Name { get; init; }
    public decimal? Price { get; init; }
    public Guid? TaxRateId { get; init; }
    public string? Brand { get; init; }
    public int? StockQuantity { get; init; }
    public int? DurationMinutes { get; init; }
    public string? Icon { get; init; }
    public string? TileColor { get; init; }

    internal CatalogItemInput ToInput() => new(Type, Name, Price, TaxRateId, Brand, StockQuantity, DurationMinutes, Icon, TileColor);
    public override string ToString() => GetType().ToString();
}
