using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Memberships.Data.DemoData;

public sealed class MembershipsDemoManifestSeeder(
    MembershipsDbContext dbContext,
    IOptionsMonitor<DemoModeOptions> demoOptions) : IPublishedDemoManifestSeeder
{
    private MembershipSeedPlan? seedPlan;

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        if (!demoOptions.CurrentValue.Enabled)
        {
            seedPlan = new MembershipSeedPlan(manifest, [], false);
            return;
        }

        var ids = manifest.Memberships.Select(item => item.Id).ToArray();
        var keys = manifest.Memberships.Select(item => new MembershipKey(item.TenantId, item.UserId)).ToHashSet();
        var tenantIds = keys.Select(item => item.TenantId).Distinct().ToArray();
        var userIds = keys.Select(item => item.UserId).Distinct().ToArray();
        var existingById = await dbContext.Memberships.AsNoTracking()
            .Where(item => ids.Contains(item.Id))
            .ToListAsync(cancellationToken);
        var existingByKey = await dbContext.Memberships.AsNoTracking()
            .Where(item => tenantIds.Contains(item.TenantId) && userIds.Contains(item.UserId))
            .ToListAsync(cancellationToken);
        Validate(manifest, existingById, existingByKey, keys);
        seedPlan = new MembershipSeedPlan(manifest, existingById, true);
    }

    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        var plan = seedPlan is { } current && ReferenceEquals(current.Manifest, manifest)
            ? current
            : throw new InvalidOperationException("The demo membership seed plan must be preflighted before it can be applied.");
        if (!plan.IncludeDemoMemberships)
        {
            return;
        }

        var existingById = plan.ExistingMemberships.ToDictionary(item => item.Id);
        foreach (var seed in manifest.Memberships)
        {
            if (!existingById.TryGetValue(seed.Id, out var membership))
            {
                dbContext.Memberships.Add(Map(seed));
                continue;
            }

            membership = dbContext.Memberships.Local.SingleOrDefault(item => item.Id == membership.Id)
                ?? dbContext.Attach(membership).Entity;
            if (membership.Role != seed.Role || membership.Status != MembershipStatus.Active.ToString())
            {
                membership.Role = seed.Role;
                membership.Status = MembershipStatus.Active.ToString();
                membership.UpdatedAtUtc = seed.CreatedAtUtc;
                membership.Version = Math.Max(1, membership.Version) + 1;
            }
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

    private static void Validate(
        PublishedDemoManifest manifest,
        IReadOnlyList<MembershipEntity> existingById,
        IReadOnlyList<MembershipEntity> existingByKey,
        IReadOnlySet<MembershipKey> keys)
    {
        var tenantIds = manifest.Tenants.Select(item => item.Id).ToHashSet();
        var userIds = manifest.Profiles.Select(item => item.UserId).ToHashSet(StringComparer.Ordinal);
        var byId = existingById.ToDictionary(item => item.Id);
        foreach (var seed in manifest.Memberships)
        {
            if (!tenantIds.Contains(seed.TenantId) || !userIds.Contains(seed.UserId))
            {
                throw new InvalidOperationException($"Demo membership '{seed.Id}' references an unknown manifest tenant or user.");
            }
            if (byId.TryGetValue(seed.Id, out var existing) &&
                (existing.TenantId != seed.TenantId || existing.UserId != seed.UserId ||
                 existing.CreatedAtUtc != seed.CreatedAtUtc))
            {
                throw new InvalidOperationException($"Demo membership '{seed.Id}' has conflicting immutable ownership fields.");
            }
        }

        foreach (var existing in existingByKey)
        {
            var key = new MembershipKey(existing.TenantId, existing.UserId);
            if (keys.Contains(key) && !manifest.Memberships.Any(seed => seed.Id == existing.Id))
            {
                throw new InvalidOperationException($"Demo membership '{key.TenantId}/{key.UserId}' is already owned by another membership.");
            }
        }
    }

    private static MembershipEntity Map(PublishedDemoMembership source) => new()
    {
        Id = source.Id,
        TenantId = source.TenantId,
        UserId = source.UserId,
        Role = source.Role,
        Status = MembershipStatus.Active.ToString(),
        CreatedAtUtc = source.CreatedAtUtc,
        UpdatedAtUtc = source.CreatedAtUtc,
        Version = 1
    };

    private sealed record MembershipKey(Guid TenantId, string UserId);
    private sealed record MembershipSeedPlan(
        PublishedDemoManifest Manifest,
        IReadOnlyList<MembershipEntity> ExistingMemberships,
        bool IncludeDemoMemberships);
}
