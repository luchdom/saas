using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.CreateCatalogItem;

internal sealed class CreateCatalogItemHandler(CatalogManagementAccess access, ICatalogManagementRepository repository)
    : IRequestHandler<CreateCatalogItemCommand, Result<CatalogItem>>
{
    public async Task<Result<CatalogItem>> Handle(CreateCatalogItemCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.GetRequiredAsync(cancellationToken);
        if (!manager.IsSuccess)
            return CatalogManagementAccess.Failure<CatalogItem>(manager);

        if (command.RequestId == Guid.Empty)
            return Result<CatalogItem>.Invalid(CatalogManagementRules.Invalid("requestId", "An item creation request ID is required."));
        var errors = CatalogManagementRules.Validate(command.Item);
        if (errors.Count != 0)
            return Result<CatalogItem>.Invalid(errors);
        return await repository.CreateItemAsync(manager.Value, command.RequestId, command.Item, cancellationToken);
    }
}
