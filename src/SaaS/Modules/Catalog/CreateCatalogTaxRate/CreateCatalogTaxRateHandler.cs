using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.CreateCatalogTaxRate;

internal sealed class CreateCatalogTaxRateHandler(CatalogManagementAccess access, ICatalogManagementRepository repository)
    : IRequestHandler<CreateCatalogTaxRateCommand, Result<CatalogTaxRate>>
{
    public async Task<Result<CatalogTaxRate>> Handle(CreateCatalogTaxRateCommand request, CancellationToken cancellationToken)
    {
        var manager = await access.GetRequiredAsync(cancellationToken);
        if (!manager.IsSuccess)
            return CatalogManagementAccess.Failure<CatalogTaxRate>(manager);

        var errors = new List<ValidationError>();
        if (!CatalogManagementRules.IsName(request.Name, CatalogManagementRules.MaximumTaxNameLength))
            errors.Add(CatalogManagementRules.Invalid("name", "Enter a tax name with no more than 80 characters."));
        if (request.Rate is null or < 0m or > 100m || decimal.Round(request.Rate.Value, 4) != request.Rate.Value)
            errors.Add(CatalogManagementRules.Invalid("rate", "Enter a rate from 0 to 100 with at most 4 decimal places."));
        if (errors.Count != 0)
            return Result<CatalogTaxRate>.Invalid(errors);

        return await repository.CreateRateAsync(manager.Value, request.Name!.Trim(), request.Rate!.Value, cancellationToken);
    }
}
