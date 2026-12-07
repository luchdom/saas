using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.UpdateCatalogItem;

internal sealed class UpdateCatalogItemHandler(CatalogManagementAccess access, ICatalogManagementRepository repository)
    : IRequestHandler<UpdateCatalogItemCommand, Result<CatalogItem>>
{
    public async Task<Result<CatalogItem>> Handle(UpdateCatalogItemCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.GetRequiredAsync(cancellationToken);
        if (!manager.IsSuccess)
            return CatalogManagementAccess.Failure<CatalogItem>(manager);
        if (command.ExpectedVersion < 1)
            return Result<CatalogItem>.Invalid(CatalogManagementRules.Invalid("expectedVersion", "An item version is required."));

        var errors = CatalogManagementRules.Validate(command.Item);
        if (errors.Count != 0)
            return Result<CatalogItem>.Invalid(errors);
        return await repository.UpdateItemAsync(manager.Value, command.Id, command.ExpectedVersion, command.Item, cancellationToken);
    }
}
