using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Staff.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Staff.Data.DemoData;

public sealed class StaffDemoManifestSeeder(StaffDbContext dbContext, StaffDemoManifestCatalog catalog,
    StaffDemoManifestValidator validator, IOptionsMonitor<DemoModeOptions> demoOptions) : IPublishedDemoManifestSeeder
{
    private (PublishedDemoManifest Manifest, IReadOnlyList<PublishedDemoStaff> Missing)? plan;

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        if (!demoOptions.CurrentValue.Enabled)
        {
            plan = (manifest, []);
            return;
        }

        await validator.ValidateAsync(manifest, cancellationToken);
        var items = catalog.Load();
        var ids = items.Select(staff => staff.Id).Distinct().ToArray();
        var existing = (await dbContext.StaffProfiles.AsNoTracking().Where(staff => ids.Contains(staff.Id))
            .Select(staff => new { staff.TenantId, staff.Id, staff.CreatedAtUtc }).ToListAsync(cancellationToken))
            .ToDictionary(staff => (staff.TenantId, staff.Id), staff => staff.CreatedAtUtc);
        var missing = new List<PublishedDemoStaff>();
        foreach (var item in items)
        {
            if (!existing.TryGetValue((item.TenantId, item.Id), out var createdAt))
                missing.Add(item);
            else if (item.CreatedAtUtc != createdAt)
                throw new InvalidOperationException("A demo staff fixture has conflicting immutable data.");
        }

        plan = (manifest, missing);
    }

    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        if (plan is not { } current || !ReferenceEquals(manifest, current.Manifest))
            throw new InvalidOperationException("The Staff seed plan must be preflighted before apply.");
        if (!demoOptions.CurrentValue.Enabled || current.Missing.Count == 0)
            return;

        foreach (var item in current.Missing)
        {
            dbContext.StaffProfiles.Add(new StaffEntity
            {
                TenantId = item.TenantId,
                Id = item.Id,
                FullName = item.FullName,
                Email = item.Email,
                Phone = item.Phone,
                AvatarColor = item.AvatarColor,
                Title = item.Title,
                CreatedAtUtc = item.CreatedAtUtc,
                UpdatedAtUtc = item.CreatedAtUtc
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
