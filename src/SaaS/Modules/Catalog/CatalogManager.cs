namespace SaaS.Modules.Catalog;

internal sealed record CatalogManager(Guid TenantId, string UserId, string CorrelationId,
    bool PricesIncludeTax);
