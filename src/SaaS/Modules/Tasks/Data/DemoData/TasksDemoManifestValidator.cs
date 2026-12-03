using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Tasks.Data.DemoData;

/// <summary>Validates Tasks references against the complete already-validated core catalog before seeders resolve.</summary>
public sealed class TasksDemoManifestValidator(ITasksDemoManifestCatalog tasksCatalog) : IPublishedDemoManifestValidator
{
    public Task ValidateAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var activeTenantIds = manifest.Tenants
            .Where(tenant => string.Equals(tenant.Status, "Active", StringComparison.Ordinal))
            .Select(tenant => tenant.Id)
            .ToHashSet();
        var errors = tasksCatalog.Load().Tasks
            .Where(task => !activeTenantIds.Contains(task.TenantId))
            .Select(task => new PublishedDemoManifestValidationError(
                TasksDemoManifestCatalog.ResourceName,
                "$.tasks",
                $"Task '{task.Id}' references a missing or inactive tenant."))
            .ToArray();

        if (errors.Length > 0)
        {
            throw new PublishedDemoManifestValidationException(errors);
        }

        return Task.CompletedTask;
    }
}
