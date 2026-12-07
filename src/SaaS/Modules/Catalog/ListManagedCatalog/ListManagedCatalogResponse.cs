using SaaS.Modules.Catalog.ListCatalog;

namespace SaaS.Modules.Catalog.ListManagedCatalog;

public sealed record ListManagedCatalogResponse(IReadOnlyList<ManagedCatalogItemResponse> Items, CatalogPaginationResponse Pagination)
{
    internal static ListManagedCatalogResponse FromPage(CatalogListPage page) => new(
        page.Items.Select(ManagedCatalogItemResponse.FromModel).ToArray(),
        new(page.Page, page.PageSize, page.TotalCount, page.Page * page.PageSize < page.TotalCount));
}
