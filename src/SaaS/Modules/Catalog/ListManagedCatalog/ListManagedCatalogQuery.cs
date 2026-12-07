using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.ListManagedCatalog;

internal sealed record ListManagedCatalogQuery(string? Type, string? Search, int Page, int PageSize)
    : IRequest<Result<CatalogListPage>>;
