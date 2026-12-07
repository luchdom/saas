namespace SaaS.Modules.Catalog.ListCatalog;

public sealed record ListCatalogResponse(IReadOnlyList<CatalogItemResponse> Items, CatalogPaginationResponse Pagination, string DefaultView)
{
    public static ListCatalogResponse FromPage(CatalogListPage page) => new(
        page.Items.Select(item => new CatalogItemResponse(item.Id, item.Type.ToString(), item.Name, item.Description,
            item.DisplayAmount, item.Currency, item.ImageUrl, item.Metadata, item.IsAvailable,
            item.Icon, item.TileColor, item.Brand, item.StockQuantity, item.DurationMinutes)).ToList(),
        new CatalogPaginationResponse(page.Page, page.PageSize, page.TotalCount, page.Page * page.PageSize < page.TotalCount),
        page.DefaultView.ToString().ToLowerInvariant());
}
