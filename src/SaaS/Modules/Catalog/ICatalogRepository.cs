namespace SaaS.Modules.Catalog;

/// <summary>Catalog mutations are internal persistence support only; this module exposes no management HTTP commands.</summary>
public interface ICatalogRepository
{
    Task<CatalogListPage> ListAsync(CatalogListCriteria criteria, CancellationToken cancellationToken);
    Task<CatalogItem?> GetByIdAsync(Guid tenantId, Guid itemId, CancellationToken cancellationToken);
    Task<CatalogItem> AddAsync(CatalogItem item, CancellationToken cancellationToken);
    Task<CatalogItem> UpdateAsync(CatalogItem item, CancellationToken cancellationToken);
    Task<CatalogItem?> ArchiveAsync(Guid tenantId, Guid itemId, DateTime archivedAtUtc, CancellationToken cancellationToken);
}
