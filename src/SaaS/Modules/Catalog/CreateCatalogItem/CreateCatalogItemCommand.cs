using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.CreateCatalogItem;

internal sealed record CreateCatalogItemCommand(Guid RequestId, CatalogItemInput Item) : IRequest<Result<CatalogItem>>;
