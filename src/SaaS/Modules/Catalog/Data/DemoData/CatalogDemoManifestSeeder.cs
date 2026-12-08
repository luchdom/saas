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
    private static readonly Guid DemoZeroTaxId = new("11200000-0000-0000-0000-000000000101");
    private const string DemoZeroTaxName = "Demo zero tax";
    private static readonly string NormalizedDemoZeroTaxName = DemoZeroTaxName.ToUpperInvariant();
    private CatalogSeedPlan? plan;

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        plan = null;
        if (!demoOptions.CurrentValue.Enabled)
        {
            plan = new CatalogSeedPlan(manifest, [], new Dictionary<Guid, CatalogItemEntity>(), []);
            return;
        }

        await validator.ValidateAsync(manifest, cancellationToken);
        var items = catalog.Load().Items;
        foreach (var item in items)
        {
            CatalogItemRules.EnsureValid(new CatalogItem(item.Id, item.TenantId, item.Type, item.Name, item.Description,
                item.DisplayAmount, item.Currency, item.ImageUrl, item.Metadata, item.IsAvailable, true, item.CreatedAtUtc, item.UpdatedAtUtc));
        }

        var itemIds = items.Select(seed => seed.Id).ToArray();
        var existing = await dbContext.CatalogItems.AsNoTracking()
            .Where(item => itemIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        foreach (var seed in items)
        {
            if (existing.TryGetValue(seed.Id, out var persisted) &&
                (persisted.TenantId != seed.TenantId || persisted.CreatedAtUtc != seed.CreatedAtUtc))
            {
                throw new InvalidOperationException($"Demo catalog item '{seed.Id}' has conflicting immutable ownership fields.");
            }
        }

        var defaultTaxTenants = items.Where(seed => CanUseDemoTax(seed) && existing.GetValueOrDefault(seed.Id)?.TaxRateId is null)
            .Select(seed => seed.TenantId)
            .Distinct()
            .ToArray();
        var missingRates = await PlanMissingRatesAsync(defaultTaxTenants, cancellationToken);
        plan = new CatalogSeedPlan(manifest, items, existing, missingRates);
    }

    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        if (plan is not { } current || !ReferenceEquals(current.Manifest, manifest))
        {
            throw new InvalidOperationException("The demo Catalog seed plan must be preflighted before it can be applied.");
        }
        if (current.Items.Count == 0)
        {
            return;
        }

        dbContext.TaxRates.AddRange(current.MissingRates);
        foreach (var seed in current.Items)
        {
            if (!current.Existing.TryGetValue(seed.Id, out var item))
            {
                dbContext.CatalogItems.Add(Map(seed));
                continue;
            }

            item = dbContext.CatalogItems.Local.SingleOrDefault(local => local.Id == item.Id) ?? dbContext.Attach(item).Entity;
            Apply(item, seed);
            if (item.TaxRateId is null && CanUseDemoTax(seed))
            {
                item.TaxRateId = DemoZeroTaxId;
                item.Version++;
            }
        }

        if (dbContext.ChangeTracker.HasChanges())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<IReadOnlyList<CatalogTaxRateEntity>> PlanMissingRatesAsync(Guid[] tenantIds, CancellationToken cancellationToken)
    {
        if (tenantIds.Length == 0)
        {
            return [];
        }

        var existing = await dbContext.TaxRates.AsNoTracking()
            .Where(rate => tenantIds.Contains(rate.TenantId) && (rate.Id == DemoZeroTaxId ||
                rate.NormalizedName == NormalizedDemoZeroTaxName))
            .ToArrayAsync(cancellationToken);
        if (existing.Any(rate => rate.Id != DemoZeroTaxId || rate.Name != DemoZeroTaxName ||
                rate.NormalizedName != NormalizedDemoZeroTaxName || rate.Rate != 0m))
        {
            throw new InvalidOperationException("The demo zero tax fixture conflicts with an existing tax rate.");
        }

        return tenantIds.Except(existing.Select(rate => rate.TenantId))
            .Select(tenantId => new CatalogTaxRateEntity
            {
                TenantId = tenantId,
                Id = DemoZeroTaxId,
                Name = DemoZeroTaxName,
                NormalizedName = NormalizedDemoZeroTaxName,
                Rate = 0m
            })
            .ToArray();
    }

    private static bool CanUseDemoTax(PublishedDemoCatalogItem item) =>
        item.Type is CatalogItemType.Product or CatalogItemType.Service && item.Currency == "BRL" && item.DisplayAmount.HasValue;

    private static CatalogItemEntity Map(PublishedDemoCatalogItem source)
    {
        var item = new CatalogItemEntity
        {
            Id = source.Id,
            TenantId = source.TenantId,
            CreatedAtUtc = source.CreatedAtUtc,
            TaxRateId = CanUseDemoTax(source) ? DemoZeroTaxId : null
        };
        Apply(item, source);
        return item;
    }

    private static void Apply(CatalogItemEntity target, PublishedDemoCatalogItem source)
    {
        target.Type = source.Type.ToString();
        target.Name = source.Name;
        target.Description = source.Description;
        target.DisplayAmount = source.DisplayAmount;
        target.Currency = source.Currency;
        target.ImageUrl = source.ImageUrl;
        target.Metadata = source.Metadata;
        target.IsAvailable = source.IsAvailable;
        target.IsActive = true;
        target.SearchText = CatalogSearchNormalizer.Normalize($"{source.Name} {source.Description} {source.Metadata}");
        target.SearchName = CatalogSearchNormalizer.Normalize(source.Name);
        target.UpdatedAtUtc = source.UpdatedAtUtc;
    }

    private sealed record CatalogSeedPlan(
        PublishedDemoManifest Manifest,
        IReadOnlyList<PublishedDemoCatalogItem> Items,
        IReadOnlyDictionary<Guid, CatalogItemEntity> Existing,
        IReadOnlyList<CatalogTaxRateEntity> MissingRates);
}
