using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Catalog.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Catalog.Data.DemoData;

/// <summary>Idempotently reconciles only validated, module-owned fictional demo records.</summary>
public sealed class CatalogDemoManifestSeeder(
    CatalogDbContext dbContext,
    ICatalogDemoManifestCatalog catalog,
    CatalogDemoManifestValidator validator,
    IOptionsMonitor<DemoModeOptions> demoOptions) : IPublishedDemoManifestSeeder
{
    private (PublishedDemoManifest Manifest, IReadOnlyList<PublishedDemoCatalogItem> Items, IReadOnlyList<CatalogItemEntity> Existing, bool IsNoOp)? plan;
    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        if (!demoOptions.CurrentValue.Enabled)
        {
            plan = (manifest, [], [], true);
            return;
        }
        await validator.ValidateAsync(manifest, cancellationToken);
        var items = catalog.Load().Items;
        foreach (var item in items)
        {
            CatalogItemRules.EnsureValid(new CatalogItem(item.Id, item.TenantId, item.Type, item.Name, item.Description,
                item.DisplayAmount, item.Currency, item.ImageUrl, item.Metadata, item.IsAvailable, true, item.CreatedAtUtc, item.UpdatedAtUtc));
        }
        var existing = await dbContext.CatalogItems.AsNoTracking().Where(item => items.Select(seed => seed.Id).Contains(item.Id)).ToListAsync(cancellationToken);
        foreach (var seed in items)
        {
            var persisted = existing.SingleOrDefault(item => item.Id == seed.Id);
            if (persisted is not null && (persisted.TenantId != seed.TenantId || persisted.CreatedAtUtc != seed.CreatedAtUtc))
                throw new InvalidOperationException($"Demo catalog item '{seed.Id}' has conflicting immutable ownership fields.");
        }
        plan = (manifest, items, existing, false);
    }
    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        if (plan is not { } current || !ReferenceEquals(current.Manifest, manifest)) throw new InvalidOperationException("The demo Catalog seed plan must be preflighted before it can be applied.");
        if (current.IsNoOp) return;
        var existing = current.Existing.ToDictionary(item => item.Id);
        foreach (var seed in current.Items)
        {
            if (!existing.TryGetValue(seed.Id, out var item)) { dbContext.CatalogItems.Add(Map(seed)); continue; }
            item = dbContext.CatalogItems.Local.SingleOrDefault(local => local.Id == item.Id) ?? dbContext.Attach(item).Entity;
            Apply(item, seed);
        }
        if (dbContext.ChangeTracker.HasChanges()) await dbContext.SaveChangesAsync(cancellationToken);
    }
    private static CatalogItemEntity Map(PublishedDemoCatalogItem source) => new() { Id = source.Id, TenantId = source.TenantId, Type = source.Type.ToString(), Name = source.Name, Description = source.Description, DisplayAmount = source.DisplayAmount, Currency = source.Currency, ImageUrl = source.ImageUrl, Metadata = source.Metadata, IsAvailable = source.IsAvailable, IsActive = true, SearchText = CatalogSearchNormalizer.Normalize($"{source.Name} {source.Description} {source.Metadata}"), SearchName = CatalogSearchNormalizer.Normalize(source.Name), CreatedAtUtc = source.CreatedAtUtc, UpdatedAtUtc = source.UpdatedAtUtc };
    private static void Apply(CatalogItemEntity target, PublishedDemoCatalogItem source) { target.Type = source.Type.ToString(); target.Name = source.Name; target.Description = source.Description; target.DisplayAmount = source.DisplayAmount; target.Currency = source.Currency; target.ImageUrl = source.ImageUrl; target.Metadata = source.Metadata; target.IsAvailable = source.IsAvailable; target.IsActive = true; target.SearchText = CatalogSearchNormalizer.Normalize($"{source.Name} {source.Description} {source.Metadata}"); target.SearchName = CatalogSearchNormalizer.Normalize(source.Name); target.UpdatedAtUtc = source.UpdatedAtUtc; }
}
