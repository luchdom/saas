using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.ArchiveCatalogItem;

internal sealed record ArchiveCatalogItemCommand(Guid Id, long ExpectedVersion) : IRequest<Result<CatalogItem>>;
