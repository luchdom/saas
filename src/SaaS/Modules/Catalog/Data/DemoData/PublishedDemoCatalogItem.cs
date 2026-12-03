namespace SaaS.Modules.Catalog.Data.DemoData;

public sealed record PublishedDemoCatalogItem(Guid Id, Guid TenantId, CatalogItemType Type, string Name, string? Description,
    decimal? DisplayAmount, string Currency, string? ImageUrl, string? Metadata, bool IsAvailable, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
