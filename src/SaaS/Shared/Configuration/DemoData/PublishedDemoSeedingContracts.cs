using Microsoft.Extensions.DependencyInjection;

namespace SaaS.Shared.Configuration.DemoData;

/// <summary>Implemented by module-owned seeders; this shared contract never owns module persistence.</summary>
public interface IPublishedDemoManifestSeeder
{
    /// <summary>Builds and caches a read-only reconciliation plan. This must not mutate persistence state.</summary>
    Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken);

    /// <summary>Applies the reconciliation plan built for this exact manifest by <see cref="PreflightAsync"/>.</summary>
    Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken);
}

/// <summary>
/// Implemented by a module's embedded manifest catalog. Validators must not resolve or write module persistence;
/// the orchestrator runs every validator before it resolves any <see cref="IPublishedDemoManifestSeeder"/>.
/// </summary>
public interface IPublishedDemoManifestValidator
{
    Task ValidateAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken);
}

public interface IPublishedDemoSeedOrchestrator
{
    Task SeedAsync(CancellationToken cancellationToken);
}

/// <summary>Loads and validates the catalog before resolving any module-owned persistence seeder.</summary>
public sealed class PublishedDemoSeedOrchestrator(
    IPublishedDemoManifestLoader manifestLoader,
    IServiceProvider serviceProvider) : IPublishedDemoSeedOrchestrator
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var manifest = manifestLoader.Load();
        var errors = new List<PublishedDemoManifestValidationError>();
        foreach (var validator in serviceProvider.GetServices<IPublishedDemoManifestValidator>())
        {
            try
            {
                await validator.ValidateAsync(manifest, cancellationToken);
            }
            catch (PublishedDemoManifestValidationException exception)
            {
                errors.AddRange(exception.Errors);
            }
        }

        if (errors.Count > 0)
        {
            throw new PublishedDemoManifestValidationException(errors);
        }

        var seeders = serviceProvider.GetServices<IPublishedDemoManifestSeeder>().ToArray();

        foreach (var seeder in seeders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await seeder.PreflightAsync(manifest, cancellationToken);
        }

        foreach (var seeder in seeders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await seeder.ApplyAsync(manifest, cancellationToken);
        }
    }
}
