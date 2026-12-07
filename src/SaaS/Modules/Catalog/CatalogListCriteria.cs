namespace SaaS.Modules.Catalog;

public sealed record CatalogListCriteria(
    Guid TenantId,
    CatalogItemType? Type,
    string? Search,
    int Page,
    int PageSize,
    bool Management = false);
