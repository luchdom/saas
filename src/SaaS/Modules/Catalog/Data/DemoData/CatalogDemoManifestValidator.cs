using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Catalog.Data.DemoData;

public sealed class CatalogDemoManifestValidator(ICatalogDemoManifestCatalog catalog) : IPublishedDemoManifestValidator
{
    public Task ValidateAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var activeTenantIds = manifest.Tenants.Where(tenant => string.Equals(tenant.Status, "Active", StringComparison.Ordinal)).Select(tenant => tenant.Id).ToHashSet();
        var errors = catalog.Load().Items.Where(item => !activeTenantIds.Contains(item.TenantId)).Select(item => new PublishedDemoManifestValidationError(
            CatalogDemoManifestCatalog.ResourceName, "$.items", $"Catalog item '{item.Id}' references a missing or inactive tenant.")).ToArray();
        if (errors.Length > 0) throw new PublishedDemoManifestValidationException(errors);
        return Task.CompletedTask;
    }
}
