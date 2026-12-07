using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Customers.Data.Entities;
using SaaS.Modules.Customers.Data.Mappers;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Customers.Data.DemoData;

public sealed class CustomersDemoManifestSeeder(
    CustomersDbContext dbContext,
    ICustomersDemoManifestCatalog catalog,
    CustomersDemoManifestValidator validator,
    IOptionsMonitor<DemoModeOptions> options) : IPublishedDemoManifestSeeder
{
    private PublishedDemoManifest? preflighted;
    private IReadOnlyList<PublishedDemoCustomer> desired = [];
    private IReadOnlyDictionary<(Guid TenantId, Guid Id), CustomerEntity> existing =
        new Dictionary<(Guid, Guid), CustomerEntity>();

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        preflighted = null;
        if (!options.CurrentValue.Enabled)
        {
            desired = [];
            preflighted = manifest;
            return;
        }

        await validator.ValidateAsync(manifest, cancellationToken);
        desired = catalog.Load().Customers;
        var byKey = new Dictionary<(Guid TenantId, Guid Id), CustomerEntity>();
        foreach (var shop in desired.GroupBy(item => item.TenantId))
        {
            var seedById = shop.ToDictionary(item => item.Id);
            var ids = seedById.Keys.ToArray();
            var shopId = shop.Key;
            var persisted = await dbContext.Customers.AsNoTracking()
                .Where(item => item.TenantId == shopId && ids.Contains(item.Id)).ToListAsync(cancellationToken);
            foreach (var item in persisted)
            {
                if (item.CreatedAtUtc != seedById[item.Id].CreatedAtUtc)
                    throw new InvalidOperationException("The Customers demo seed has conflicting immutable ownership fields.");
                byKey.Add((item.TenantId, item.Id), item);
            }
        }

        existing = byKey;
        preflighted = manifest;
    }

    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        if (!ReferenceEquals(manifest, preflighted))
            throw new InvalidOperationException("Preflight the Customers demo seed before applying it.");
        if (desired.Count == 0)
            return;

        foreach (var source in desired)
        {
            if (!existing.TryGetValue((source.TenantId, source.Id), out var current))
            {
                var row = new CustomerEntity { TenantId = source.TenantId, Id = source.Id,
                    CreatedAtUtc = source.CreatedAtUtc, UpdatedAtUtc = source.UpdatedAtUtc };
                CustomerDataMapper.Apply(row, source.Details);
                dbContext.Customers.Add(row);
                continue;
            }

            if (CustomerDataMapper.Details(current) == source.Details &&
                current.UpdatedAtUtc == source.UpdatedAtUtc && current.ArchivedAtUtc is null)
                continue;

            var target = dbContext.Customers.Local.SingleOrDefault(item => item.Id == source.Id && item.TenantId == source.TenantId)
                ?? dbContext.Attach(current).Entity;
            CustomerDataMapper.Apply(target, source.Details);
            target.UpdatedAtUtc = source.UpdatedAtUtc;
            target.ArchivedAtUtc = null;
            target.Version++;
        }

        if (dbContext.ChangeTracker.HasChanges())
            await dbContext.SaveChangesAsync(cancellationToken);
    }
}
