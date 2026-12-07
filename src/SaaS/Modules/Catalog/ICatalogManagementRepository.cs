using Ardalis.Result;

namespace SaaS.Modules.Catalog;

internal interface ICatalogManagementRepository
{
    Task<IReadOnlyList<CatalogTaxRate>> ListRatesAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<Result<CatalogTaxRate>> CreateRateAsync(CatalogManager manager, string name, decimal rate, CancellationToken cancellationToken);
    Task<Result<CatalogItem>> CreateItemAsync(CatalogManager manager, Guid requestId, CatalogItemInput item, CancellationToken cancellationToken);
    Task<Result<CatalogItem>> UpdateItemAsync(CatalogManager manager, Guid id, long expectedVersion, CatalogItemInput item, CancellationToken cancellationToken);
    Task<Result<CatalogItem>> ArchiveItemAsync(CatalogManager manager, Guid id, long expectedVersion, CancellationToken cancellationToken);
}
