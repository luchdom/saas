using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.ArchiveCatalogItem;

internal sealed class ArchiveCatalogItemHandler(CatalogManagementAccess access, ICatalogManagementRepository repository)
    : IRequestHandler<ArchiveCatalogItemCommand, Result<CatalogItem>>
{
    public async Task<Result<CatalogItem>> Handle(ArchiveCatalogItemCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.GetRequiredAsync(cancellationToken);
        if (!manager.IsSuccess)
            return CatalogManagementAccess.Failure<CatalogItem>(manager);
        if (command.ExpectedVersion < 1)
            return Result<CatalogItem>.Invalid(CatalogManagementRules.Invalid("expectedVersion", "An item version is required."));

        return await repository.ArchiveItemAsync(manager.Value, command.Id, command.ExpectedVersion, cancellationToken);
    }
}
