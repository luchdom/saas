using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.ListManagedCatalog;

internal sealed class ListManagedCatalogHandler(CatalogManagementAccess access, ICatalogRepository repository)
    : IRequestHandler<ListManagedCatalogQuery, Result<CatalogListPage>>
{
    public async Task<Result<CatalogListPage>> Handle(ListManagedCatalogQuery request, CancellationToken cancellationToken)
    {
        var manager = await access.GetRequiredAsync(cancellationToken);
        if (!manager.IsSuccess)
            return CatalogManagementAccess.Failure<CatalogListPage>(manager);
        if (!CatalogManagementRules.TryManagedType(request.Type, out var type))
            return Result<CatalogListPage>.Invalid(CatalogManagementRules.Invalid("type", "Select Products or Services."));
        if (request.Page is < 1 or > 10_000)
            return Result<CatalogListPage>.Invalid(CatalogManagementRules.Invalid("page", "Page must be between 1 and 10000."));
        if (request.PageSize is < 1 or > 48)
            return Result<CatalogListPage>.Invalid(CatalogManagementRules.Invalid("pageSize", "Page size must be between 1 and 48."));
        if (request.Search is { Length: > 160 })
            return Result<CatalogListPage>.Invalid(CatalogManagementRules.Invalid("search", "Search must not exceed 160 characters."));

        var page = await repository.ListAsync(new(manager.Value.TenantId, type, request.Search,
            request.Page, request.PageSize, Management: true), cancellationToken);
        return Result<CatalogListPage>.Success(page with
        {
            Items = page.Items.Select(item => item with
            {
                PayablePrice = CatalogPricing.PayablePrice(item, manager.Value.PricesIncludeTax)
            }).ToArray()
        });
    }
}
