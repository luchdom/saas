namespace SaaS.Modules.Catalog;

/// <summary>Safe sell-surface representation. It is not a sale, inventory ledger, or management model.</summary>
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
    DateTime UpdatedAtUtc);
