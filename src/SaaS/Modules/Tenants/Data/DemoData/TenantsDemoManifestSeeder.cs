using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Tenants.Data.DemoData;

/// <summary>Reconciles only manifest-owned tenant fixtures.</summary>
public sealed class TenantsDemoManifestSeeder(TenantsDbContext dbContext) : IPublishedDemoManifestSeeder
{
    private TenantsSeedPlan? seedPlan;

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        var ids = manifest.Tenants.Select(item => item.Id).ToArray();
        var slugs = manifest.Tenants.Select(item => item.Slug).ToArray();
        var existing = await dbContext.Tenants.AsNoTracking()
            .Where(item => ids.Contains(item.Id) || slugs.Contains(item.Slug))
            .ToListAsync(cancellationToken);
        Validate(manifest.Tenants, existing);
        seedPlan = new TenantsSeedPlan(manifest, existing);
    }

    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        var plan = seedPlan is { } current && ReferenceEquals(current.Manifest, manifest)
            ? current
            : throw new InvalidOperationException("The demo tenant seed plan must be preflighted before it can be applied.");
        var existingById = plan.ExistingTenants.ToDictionary(item => item.Id);
        foreach (var seed in manifest.Tenants)
        {
            if (!existingById.TryGetValue(seed.Id, out var tenant))
            {
                dbContext.Tenants.Add(Map(seed));
                continue;
            }

            tenant = dbContext.Tenants.Local.SingleOrDefault(item => item.Id == tenant.Id)
                ?? dbContext.Attach(tenant).Entity;
            tenant.Name = seed.Name;
            tenant.Status = seed.Status;
            tenant.UpdatedAtUtc = seed.UpdatedAtUtc;
        }

        if (dbContext.ChangeTracker.HasChanges())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task SeedAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        await PreflightAsync(manifest, cancellationToken);
        await ApplyAsync(manifest, cancellationToken);
    }

    private static void Validate(IReadOnlyList<PublishedDemoTenant> seeds, IReadOnlyList<TenantEntity> existing)
    {
        var byId = existing.ToDictionary(item => item.Id);
        var bySlug = existing.ToDictionary(item => item.Slug, StringComparer.Ordinal);
        foreach (var seed in seeds)
        {
            if (byId.TryGetValue(seed.Id, out var idMatch) &&
                (idMatch.Slug != seed.Slug || idMatch.CreatedAtUtc != seed.CreatedAtUtc))
            {
                throw new InvalidOperationException($"Demo tenant '{seed.Id}' has conflicting immutable ownership fields.");
            }
            if (bySlug.TryGetValue(seed.Slug, out var slugMatch) && slugMatch.Id != seed.Id)
            {
                throw new InvalidOperationException($"Demo tenant slug '{seed.Slug}' is already owned by another tenant.");
            }
        }
    }

    private static TenantEntity Map(PublishedDemoTenant source) => new()
    {
        Id = source.Id,
        Name = source.Name,
        Slug = source.Slug,
        Status = source.Status,
        CreatedAtUtc = source.CreatedAtUtc,
        UpdatedAtUtc = source.UpdatedAtUtc
    };

    private sealed record TenantsSeedPlan(PublishedDemoManifest Manifest, IReadOnlyList<TenantEntity> ExistingTenants);
}
