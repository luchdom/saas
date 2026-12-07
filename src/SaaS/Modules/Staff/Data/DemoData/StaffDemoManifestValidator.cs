using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Staff.Data.DemoData;

public sealed class StaffDemoManifestValidator(StaffDemoManifestCatalog catalog) : IPublishedDemoManifestValidator
{
    public Task ValidateAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tenants = manifest.Tenants.Where(tenant => tenant.Status == "Active").Select(tenant => tenant.Id).ToHashSet();
        var errors = catalog.Load().Select((item, index) => (item, index))
            .Where(entry => !tenants.Contains(entry.item.TenantId))
            .Select(entry => new PublishedDemoManifestValidationError(StaffDemoManifestCatalog.ResourceName,
                $"$.items[{entry.index}].tenantId", "The staff fixture requires an active demo tenant."))
            .ToArray();
        if (errors.Length > 0)
            throw new PublishedDemoManifestValidationException(errors);

        return Task.CompletedTask;
    }
}
