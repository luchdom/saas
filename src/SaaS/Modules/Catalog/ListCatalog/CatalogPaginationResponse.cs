namespace SaaS.Modules.Catalog.ListCatalog;

public sealed record CatalogPaginationResponse(int Page, int PageSize, int TotalCount, bool HasNextPage);
