using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.UpdateCatalogItem;

internal sealed record UpdateCatalogItemCommand(Guid Id, long ExpectedVersion, CatalogItemInput Item) : IRequest<Result<CatalogItem>>;
