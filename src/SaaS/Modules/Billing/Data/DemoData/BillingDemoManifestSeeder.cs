using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Billing.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Billing.Data.DemoData;

/// <summary>Reconciles only provider-free subscriptions declared by the validated demo manifest.</summary>
public sealed class BillingDemoManifestSeeder(
    BillingDbContext dbContext,
    IOptionsMonitor<DemoModeOptions> demoOptions) : IPublishedDemoManifestSeeder
{
    private BillingSeedPlan? seedPlan;

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        if (!demoOptions.CurrentValue.Enabled)
        {
            seedPlan = BillingSeedPlan.Disabled(manifest);
            return;
        }

        var subscriptionIds = manifest.Subscriptions.Select(subscription => subscription.Id).ToArray();
        var tenantIds = manifest.Subscriptions.Select(subscription => subscription.TenantId).Distinct().ToArray();
        var existingSubscriptions = await dbContext.TenantSubscriptions
            .AsNoTracking()
            .Where(subscription => subscriptionIds.Contains(subscription.Id))
            .ToListAsync(cancellationToken);
        var currentSubscriptions = await dbContext.TenantSubscriptions
            .AsNoTracking()
            .Where(subscription => tenantIds.Contains(subscription.TenantId) && subscription.Status != nameof(TenantSubscriptionStatus.Canceled))
            .ToListAsync(cancellationToken);

        ValidateSubscriptions(manifest, existingSubscriptions, currentSubscriptions);

        seedPlan = new BillingSeedPlan(manifest, existingSubscriptions, true);
    }

    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        var plan = GetPlan(manifest);
        if (!plan.Enabled)
        {
            return;
        }

        var existingById = plan.ExistingSubscriptions.ToDictionary(subscription => subscription.Id);
        foreach (var seed in manifest.Subscriptions)
        {
            if (!existingById.TryGetValue(seed.Id, out var subscription))
            {
                dbContext.TenantSubscriptions.Add(Map(seed));
                continue;
            }

            subscription = ResolveTrackedSubscription(subscription);
            subscription.PlanCode = seed.PlanCode;
            subscription.Status = seed.Status;
            subscription.CurrentPeriodStartUtc = seed.CurrentPeriodStartUtc;
            subscription.CurrentPeriodEndUtc = seed.CurrentPeriodEndUtc;
            subscription.CancelAtPeriodEnd = seed.CancelAtPeriodEnd;
            subscription.UpdatedAtUtc = seed.UpdatedAtUtc;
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

    private BillingSeedPlan GetPlan(PublishedDemoManifest manifest) =>
        seedPlan is { } plan && ReferenceEquals(plan.Manifest, manifest)
            ? plan
            : throw new InvalidOperationException("The demo billing seed plan must be preflighted before it can be applied.");

    private TenantSubscriptionEntity ResolveTrackedSubscription(TenantSubscriptionEntity detachedSubscription) =>
        dbContext.TenantSubscriptions.Local.SingleOrDefault(subscription => subscription.Id == detachedSubscription.Id)
            ?? dbContext.Attach(detachedSubscription).Entity;

    private static void ValidateSubscriptions(
        PublishedDemoManifest manifest,
        IReadOnlyList<TenantSubscriptionEntity> existingSubscriptions,
        IReadOnlyList<TenantSubscriptionEntity> currentSubscriptions)
    {
        var tenantIds = manifest.Tenants.Select(tenant => tenant.Id).ToHashSet();
        var existingById = existingSubscriptions.ToDictionary(subscription => subscription.Id);
        var manifestByTenant = manifest.Subscriptions.ToDictionary(subscription => subscription.TenantId);

        foreach (var seed in manifest.Subscriptions)
        {
            if (!tenantIds.Contains(seed.TenantId) ||
                !string.Equals(seed.Provider, nameof(SubscriptionProvider.Local), StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Demo subscription '{seed.Id}' has unsupported ownership fields.");
            }

            if (existingById.TryGetValue(seed.Id, out var byId) &&
                (byId.TenantId != seed.TenantId ||
                 !string.Equals(byId.Provider, seed.Provider, StringComparison.Ordinal) ||
                 byId.CreatedAtUtc != seed.CreatedAtUtc ||
                 byId.ExternalCustomerId is not null ||
                 byId.ExternalSubscriptionId is not null))
            {
                throw new InvalidOperationException($"Demo subscription '{seed.Id}' has conflicting immutable ownership fields.");
            }
        }

        foreach (var current in currentSubscriptions)
        {
            if (manifestByTenant.TryGetValue(current.TenantId, out var seed) && current.Id != seed.Id)
            {
                throw new InvalidOperationException($"Demo tenant '{current.TenantId}' already has a current subscription owned by another record.");
            }
        }
    }

    private static TenantSubscriptionEntity Map(PublishedDemoSubscription source) => new()
    {
        Id = source.Id,
        TenantId = source.TenantId,
        Provider = source.Provider,
        ExternalCustomerId = null,
        ExternalSubscriptionId = null,
        PlanCode = source.PlanCode,
        Status = source.Status,
        CurrentPeriodStartUtc = source.CurrentPeriodStartUtc,
        CurrentPeriodEndUtc = source.CurrentPeriodEndUtc,
        CancelAtPeriodEnd = source.CancelAtPeriodEnd,
        CreatedAtUtc = source.CreatedAtUtc,
        UpdatedAtUtc = source.UpdatedAtUtc
    };

    private sealed record BillingSeedPlan(
        PublishedDemoManifest Manifest,
        IReadOnlyList<TenantSubscriptionEntity> ExistingSubscriptions,
        bool Enabled)
    {
        public static BillingSeedPlan Disabled(PublishedDemoManifest manifest) => new(manifest, [], false);
    }
}
