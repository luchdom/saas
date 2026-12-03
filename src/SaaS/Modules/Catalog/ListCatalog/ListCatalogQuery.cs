using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.ListCatalog;

public sealed record ListCatalogQuery(string? Type, string? Search, int Page, int PageSize) : IRequest<Result<CatalogListPage>>;
