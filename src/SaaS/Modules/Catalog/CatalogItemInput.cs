namespace SaaS.Modules.Catalog;

internal sealed record CatalogItemInput(string? Type, string? Name, decimal? Price, Guid? TaxRateId,
    string? Brand, int? StockQuantity, int? DurationMinutes, string? Icon, string? TileColor);
