namespace SaaS.Modules.Catalog.ListCatalog;

public sealed record CatalogItemResponse(Guid Id, string Type, string Name, string? Description, decimal? DisplayAmount,
    string Currency, string? ImageUrl, string? Metadata, bool IsAvailable,
    string? Icon = null, string? TileColor = null, string? Brand = null, int? StockQuantity = null, int? DurationMinutes = null);
