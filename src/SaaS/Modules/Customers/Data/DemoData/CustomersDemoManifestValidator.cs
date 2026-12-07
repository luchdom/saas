using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Customers.Data.DemoData;

public sealed class CustomersDemoManifestValidator(ICustomersDemoManifestCatalog catalog) : IPublishedDemoManifestValidator
{
    public Task ValidateAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var activeTenants = manifest.Tenants.Where(tenant => tenant.Status == "Active").Select(tenant => tenant.Id).ToHashSet();
        var errors = catalog.Load().Customers
            .Where(customer => !activeTenants.Contains(customer.TenantId))
            .Select(_ => new PublishedDemoManifestValidationError(CustomersDemoManifestCatalog.ResourceName, "$.customers",
                "A fictional customer refers to a missing or inactive tenant.")).ToArray();
        if (errors.Length != 0)
            throw new PublishedDemoManifestValidationException(errors);
        return Task.CompletedTask;
    }
}
