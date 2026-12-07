using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Catalog.ListCatalogTaxRates;

internal sealed class ListCatalogTaxRatesHandler(CatalogManagementAccess access, ICatalogManagementRepository repository)
    : IRequestHandler<ListCatalogTaxRatesQuery, Result<IReadOnlyList<CatalogTaxRate>>>
{
    public async Task<Result<IReadOnlyList<CatalogTaxRate>>> Handle(ListCatalogTaxRatesQuery request, CancellationToken cancellationToken)
    {
        var manager = await access.GetRequiredAsync(cancellationToken);
        if (!manager.IsSuccess)
            return CatalogManagementAccess.Failure<IReadOnlyList<CatalogTaxRate>>(manager);
        var rates = await repository.ListRatesAsync(manager.Value.TenantId, cancellationToken);
        return Result<IReadOnlyList<CatalogTaxRate>>.Success(rates);
    }
}
