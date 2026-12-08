using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Modules.Tenants.ProvisionPosShop;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Tenants.Data.DemoData;

/// <summary>Reconciles only manifest-owned tenant fixtures.</summary>
public sealed class TenantsDemoManifestSeeder(
    TenantsDbContext dbContext,
    IOptionsMonitor<DemoModeOptions> demoOptions) : IPublishedDemoManifestSeeder
{
    private static readonly Guid ExampleRetailTenantId = new("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
    private static readonly Guid ExampleRetailLocationId = new("11500000-0000-0000-0000-000000000001");
    private static readonly Guid ExampleRetailRegisterId = new("11500000-0000-0000-0000-000000000002");
    private const string ExampleRetailOwnerId = "demo-owner-001";
    private TenantsSeedPlan? seedPlan;

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        seedPlan = null;
        ArgumentNullException.ThrowIfNull(manifest);
        var ids = manifest.Tenants.Select(item => item.Id).ToArray();
        var slugs = manifest.Tenants.Select(item => item.Slug).ToArray();
        var existing = await dbContext.Tenants.AsNoTracking()
            .Where(item => ids.Contains(item.Id) || slugs.Contains(item.Slug))
            .ToListAsync(cancellationToken);
        Validate(manifest.Tenants, existing);
        var newShop = demoOptions.CurrentValue.Enabled
            ? await PlanExampleRetailShopAsync(manifest, cancellationToken)
            : null;
        seedPlan = new TenantsSeedPlan(manifest, existing, newShop);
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

        if (plan.NewShop is not null)
        {
            dbContext.PosShops.Add(plan.NewShop);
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

    private async Task<PosShopEntity?> PlanExampleRetailShopAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        var tenant = manifest.Tenants.SingleOrDefault(item =>
            item.Id == ExampleRetailTenantId && item.Status == TenantStatus.Active.ToString());
        if (tenant is null)
        {
            return null;
        }

        var owner = manifest.Profiles.SingleOrDefault(profile =>
            profile.UserId == ExampleRetailOwnerId && profile.PlatformRole == "User" && profile.Status == "Active");
        if (tenant.Slug != "example-retail" || owner is null || !manifest.Memberships.Any(membership =>
                membership.TenantId == tenant.Id && membership.UserId == owner.UserId && membership.Role == "Owner"))
        {
            throw new InvalidOperationException("The Example Retail POS fixture requires its manifest-owned tenant and owner.");
        }

        var options = new ProvisionPosShopOptions
        {
            TenantSlug = tenant.Slug,
            TenantName = tenant.Name,
            OwnerEmail = owner.Email,
            LocationName = "São Paulo Centro",
            RegisterName = "Register 1",
            PricingMode = "inclusive"
        };
        if (!options.IsValid())
        {
            throw new InvalidOperationException("The Example Retail POS fixture settings are invalid.");
        }

        var existing = await dbContext.PosShops.AsNoTracking()
            .Where(shop => shop.TenantId == tenant.Id || shop.LocationId == ExampleRetailLocationId ||
                shop.RegisterId == ExampleRetailRegisterId)
            .ToListAsync(cancellationToken);
        if (existing.Any(shop => shop.TenantId != tenant.Id || shop.LocationId != ExampleRetailLocationId ||
                shop.RegisterId != ExampleRetailRegisterId || shop.InitialOwnerUserId != owner.UserId))
        {
            throw new InvalidOperationException("The Example Retail POS fixture conflicts with an existing shop.");
        }

        return existing.Count > 0 ? null : new PosShopEntity
        {
            TenantId = tenant.Id,
            LocationId = ExampleRetailLocationId,
            LocationName = options.LocationName,
            RegisterId = ExampleRetailRegisterId,
            RegisterName = options.RegisterName,
            PricesIncludeTax = options.PricesIncludeTax,
            InitialOwnerUserId = owner.UserId
        };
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

    private sealed record TenantsSeedPlan(
        PublishedDemoManifest Manifest,
        IReadOnlyList<TenantEntity> ExistingTenants,
        PosShopEntity? NewShop);
}
