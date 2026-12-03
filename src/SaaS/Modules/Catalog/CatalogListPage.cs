namespace SaaS.Modules.Catalog;

public sealed record CatalogListPage(
    IReadOnlyList<CatalogItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    CatalogViewMode DefaultView);
