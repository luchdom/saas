using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Billing.Data;
using SaaS.Modules.Billing.Data.DemoData;
using SaaS.Modules.Billing.Data.Entities;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.DemoData;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.DemoData;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Behavioral.Tests;

public sealed class PublishedDemoSeedingTests
{
    [Fact]
    public async Task Tenant_Seeder_Reconciles_Manifest_Rows_Without_Touching_Unrelated_Rows()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await using var tenantsContext = CreateTenantsContext();
        await using var membershipsContext = CreateMembershipsContext();
        var unrelatedTenant = new TenantEntity
        {
            Id = Guid.NewGuid(), Name = "Unrelated", Slug = "unrelated", Status = "Active",
            CreatedAtUtc = DateTime.UnixEpoch, UpdatedAtUtc = DateTime.UnixEpoch
        };
        var unrelatedMembership = new MembershipEntity
        {
            Id = Guid.NewGuid(), TenantId = unrelatedTenant.Id, UserId = "unrelated-user", Role = "Owner",
            Status = "Active", CreatedAtUtc = DateTime.UnixEpoch, UpdatedAtUtc = DateTime.UnixEpoch, Version = 1
        };
        tenantsContext.Add(unrelatedTenant);
        membershipsContext.Add(unrelatedMembership);
        await tenantsContext.SaveChangesAsync();
        await membershipsContext.SaveChangesAsync();

        var tenantSeeder = new TenantsDemoManifestSeeder(tenantsContext, EnabledDemoModeOptions);
        var membershipSeeder = new MembershipsDemoManifestSeeder(membershipsContext, EnabledDemoModeOptions);
        await tenantSeeder.SeedAsync(manifest, CancellationToken.None);
        await membershipSeeder.SeedAsync(manifest, CancellationToken.None);
        await tenantSeeder.SeedAsync(manifest, CancellationToken.None);
        await membershipSeeder.SeedAsync(manifest, CancellationToken.None);

        var tenants = await tenantsContext.Tenants.AsNoTracking().ToListAsync();
        var memberships = await membershipsContext.Memberships.AsNoTracking().ToListAsync();
        Assert.Equal(manifest.Tenants.Count + 1, tenants.Count);
        Assert.Equal(manifest.Memberships.Count + 1, memberships.Count);
        Assert.Contains(tenants, tenant => tenant.Id == unrelatedTenant.Id && tenant.Name == "Unrelated");
        Assert.Contains(memberships, membership => membership.Id == unrelatedMembership.Id && membership.Role == "Owner");
        Assert.Equal(2, memberships.Count(membership => membership.UserId == "demo-user-001"));
        Assert.DoesNotContain(memberships, membership => membership.UserId is "demo-support-001" or "demo-admin-001");
    }

    [Fact]
    public async Task Tenant_Seeder_Preserves_Legacy_Memberships_And_Reconciles_Current_Manifest_Memberships()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await using var dbContext = CreateMembershipsContext();
        dbContext.Memberships.AddRange(LegacyMembershipFixtures.Select(Map));
        await dbContext.SaveChangesAsync();

        var seeder = new MembershipsDemoManifestSeeder(dbContext, EnabledDemoModeOptions);
        await seeder.SeedAsync(manifest, CancellationToken.None);
        await seeder.SeedAsync(manifest, CancellationToken.None);

        var memberships = await dbContext.Memberships.AsNoTracking().ToListAsync();
        Assert.Equal(manifest.Memberships.Count + LegacyMembershipFixtures.Length, memberships.Count);

        foreach (var legacy in LegacyMembershipFixtures)
        {
            var persisted = Assert.Single(memberships, membership => membership.Id == legacy.Id);
            Assert.Equal(legacy.TenantId, persisted.TenantId);
            Assert.Equal(legacy.UserId, persisted.UserId);
            Assert.Equal(legacy.Role, persisted.Role);
            Assert.Equal(legacy.CreatedAtUtc, persisted.CreatedAtUtc);
        }

        foreach (var current in manifest.Memberships)
        {
            var persisted = Assert.Single(memberships, membership => membership.Id == current.Id);
            Assert.Equal(current.TenantId, persisted.TenantId);
            Assert.Equal(current.UserId, persisted.UserId);
            Assert.Equal(current.Role, persisted.Role);
            Assert.Equal(current.CreatedAtUtc, persisted.CreatedAtUtc);
        }
    }

    [Fact]
    public async Task Tenant_Seeder_Updates_Only_Approved_Mutable_Fields()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await using var tenantsContext = CreateTenantsContext();
        await using var membershipsContext = CreateMembershipsContext();
        var tenantSeeder = new TenantsDemoManifestSeeder(tenantsContext, EnabledDemoModeOptions);
        var membershipSeeder = new MembershipsDemoManifestSeeder(membershipsContext, EnabledDemoModeOptions);
        await tenantSeeder.SeedAsync(manifest, CancellationToken.None);
        await membershipSeeder.SeedAsync(manifest, CancellationToken.None);

        var source = manifest.Tenants.First();
        var changedTenant = source with
        {
            Name = "Renamed fixture",
            Status = "Inactive",
            UpdatedAtUtc = source.UpdatedAtUtc.AddDays(1)
        };
        var changedMembership = manifest.Memberships.First();
        var changedManifest = Replace(manifest,
            tenants: manifest.Tenants.Select(tenant => tenant.Id == changedTenant.Id ? changedTenant : tenant),
            memberships: manifest.Memberships.Select(membership => membership.Id == changedMembership.Id
                ? membership with { Role = "Owner" }
                : membership));

        await tenantSeeder.SeedAsync(changedManifest, CancellationToken.None);
        await membershipSeeder.SeedAsync(changedManifest, CancellationToken.None);

        var tenant = await tenantsContext.Tenants.SingleAsync(item => item.Id == changedTenant.Id);
        var membership = await membershipsContext.Memberships.SingleAsync(item => item.Id == changedMembership.Id);
        Assert.Equal(changedTenant.Name, tenant.Name);
        Assert.Equal(changedTenant.Status, tenant.Status);
        Assert.Equal(changedTenant.UpdatedAtUtc, tenant.UpdatedAtUtc);
        Assert.Equal(source.Slug, tenant.Slug);
        Assert.Equal(source.CreatedAtUtc, tenant.CreatedAtUtc);
        Assert.Equal("Owner", membership.Role);
        Assert.Equal(changedMembership.TenantId, membership.TenantId);
        Assert.Equal(changedMembership.UserId, membership.UserId);
        Assert.Equal(changedMembership.CreatedAtUtc, membership.CreatedAtUtc);
    }

    [Fact]
    public async Task Tenant_Seeder_Validates_All_Conflicts_Before_Any_Write()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await using var dbContext = CreateTenantsContext();
        var first = manifest.Tenants.First();
        dbContext.Tenants.Add(new TenantEntity
        {
            Id = first.Id, Name = "Original", Slug = "different-slug", Status = "Active",
            CreatedAtUtc = first.CreatedAtUtc, UpdatedAtUtc = first.UpdatedAtUtc
        });
        await dbContext.SaveChangesAsync();

        var seeder = new TenantsDemoManifestSeeder(dbContext, EnabledDemoModeOptions);
        await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.SeedAsync(manifest, CancellationToken.None));

        Assert.Single(await dbContext.Tenants.AsNoTracking().ToListAsync());
        Assert.Equal("Original", (await dbContext.Tenants.SingleAsync()).Name);
    }

    [Fact]
    public async Task Membership_Seeder_Rejects_Alternate_Key_Conflict()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        var membership = manifest.Memberships.First();
        await using var dbContext = CreateMembershipsContext();
        dbContext.Memberships.Add(new MembershipEntity
        {
            Id = Guid.NewGuid(), TenantId = membership.TenantId, UserId = membership.UserId,
            Role = "Member", Status = "Active", CreatedAtUtc = membership.CreatedAtUtc,
            UpdatedAtUtc = membership.CreatedAtUtc, Version = 1
        });
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new MembershipsDemoManifestSeeder(dbContext, EnabledDemoModeOptions)
                .SeedAsync(manifest, CancellationToken.None));

        Assert.Single(await dbContext.Memberships.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task Tenant_Seeder_Skips_Demo_Memberships_When_Demo_Mode_Is_Disabled()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await using var tenantsContext = CreateTenantsContext();
        await using var membershipsContext = CreateMembershipsContext();
        var tenantSeeder = new TenantsDemoManifestSeeder(tenantsContext, DisabledDemoModeOptions);
        var membershipSeeder = new MembershipsDemoManifestSeeder(membershipsContext, DisabledDemoModeOptions);

        await tenantSeeder.SeedAsync(manifest, CancellationToken.None);
        await membershipSeeder.SeedAsync(manifest, CancellationToken.None);

        Assert.Equal(manifest.Tenants.Count, await tenantsContext.Tenants.CountAsync());
        Assert.Empty(await tenantsContext.PosShops.ToListAsync());
        Assert.Empty(await membershipsContext.Memberships.ToListAsync());
    }

    [Fact]
    public async Task Billing_Seeder_Reconciles_Provider_Free_Subscription_And_Fails_Closed_For_Current_Conflict()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await using var dbContext = CreateBillingContext();
        var seeder = new BillingDemoManifestSeeder(dbContext, EnabledDemoModeOptions);

        await seeder.SeedAsync(manifest, CancellationToken.None);
        await seeder.SeedAsync(manifest, CancellationToken.None);

        var source = Assert.Single(manifest.Subscriptions);
        var changed = Replace(manifest, subscriptions: [source with
        {
            PlanCode = "updated-plan",
            Status = "Paused",
            CurrentPeriodEndUtc = source.CurrentPeriodEndUtc.AddDays(1),
            CancelAtPeriodEnd = true,
            UpdatedAtUtc = source.UpdatedAtUtc.AddDays(1)
        }]);
        await seeder.SeedAsync(changed, CancellationToken.None);

        var subscription = Assert.Single(await dbContext.TenantSubscriptions.AsNoTracking().ToListAsync());
        Assert.Equal("updated-plan", subscription.PlanCode);
        Assert.Equal("Paused", subscription.Status);
        Assert.True(subscription.CancelAtPeriodEnd);
        Assert.Null(subscription.ExternalCustomerId);
        Assert.Null(subscription.ExternalSubscriptionId);

        dbContext.TenantSubscriptions.Add(new TenantSubscriptionEntity
        {
            Id = Guid.NewGuid(), TenantId = source.TenantId, Provider = "Local", PlanCode = "other",
            Status = "Active", CurrentPeriodStartUtc = source.CurrentPeriodStartUtc,
            CurrentPeriodEndUtc = source.CurrentPeriodEndUtc, CreatedAtUtc = source.CreatedAtUtc,
            UpdatedAtUtc = source.UpdatedAtUtc
        });
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.SeedAsync(manifest, CancellationToken.None));
        Assert.Equal(2, await dbContext.TenantSubscriptions.CountAsync());
    }

    [Fact]
    public async Task Billing_Seeder_Rejects_External_Provider_Identifiers_On_Manifest_Owned_Row()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        var seed = Assert.Single(manifest.Subscriptions);
        await using var dbContext = CreateBillingContext();
        dbContext.TenantSubscriptions.Add(new TenantSubscriptionEntity
        {
            Id = seed.Id, TenantId = seed.TenantId, Provider = seed.Provider,
            ExternalCustomerId = "customer-not-allowed", PlanCode = seed.PlanCode, Status = seed.Status,
            CurrentPeriodStartUtc = seed.CurrentPeriodStartUtc, CurrentPeriodEndUtc = seed.CurrentPeriodEndUtc,
            CreatedAtUtc = seed.CreatedAtUtc, UpdatedAtUtc = seed.UpdatedAtUtc
        });
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new BillingDemoManifestSeeder(dbContext, EnabledDemoModeOptions).SeedAsync(manifest, CancellationToken.None));

        var persisted = Assert.Single(await dbContext.TenantSubscriptions.AsNoTracking().ToListAsync());
        Assert.Equal("customer-not-allowed", persisted.ExternalCustomerId);
    }

    [Fact]
    public async Task Billing_Seeder_Skips_Subscription_When_Demo_Mode_Is_Disabled()
    {
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await using var dbContext = CreateBillingContext();

        await new BillingDemoManifestSeeder(dbContext, DisabledDemoModeOptions).SeedAsync(manifest, CancellationToken.None);

        Assert.Empty(await dbContext.TenantSubscriptions.ToListAsync());
    }

    private static PublishedDemoManifest Replace(
        PublishedDemoManifest source,
        IEnumerable<PublishedDemoTenant>? tenants = null,
        IEnumerable<PublishedDemoMembership>? memberships = null,
        IEnumerable<PublishedDemoSubscription>? subscriptions = null) => new(
        source.PlatformRoles,
        source.Profiles,
        tenants?.ToArray() ?? source.Tenants,
        memberships?.ToArray() ?? source.Memberships,
        subscriptions?.ToArray() ?? source.Subscriptions);

    private static TenantsDbContext CreateTenantsContext() => new(
        new DbContextOptionsBuilder<TenantsDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static MembershipsDbContext CreateMembershipsContext() => new(
        new DbContextOptionsBuilder<MembershipsDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static BillingDbContext CreateBillingContext() => new(
        new DbContextOptionsBuilder<BillingDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static MembershipEntity Map(LegacyMembershipFixture source) => new()
    {
        Id = source.Id,
        TenantId = source.TenantId,
        UserId = source.UserId,
        Role = source.Role,
        Status = "Active",
        CreatedAtUtc = source.CreatedAtUtc,
        UpdatedAtUtc = source.CreatedAtUtc,
        Version = 1
    };

    private static readonly LegacyMembershipFixture[] LegacyMembershipFixtures =
    [
        new(
            Guid.Parse("7f6388f2-b1c5-46d3-9a49-06ac1cfa1302"),
            Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202"),
            "demo-support-001",
            "Member",
            new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc)),
        new(
            Guid.Parse("7f6388f2-b1c5-46d3-9a49-06ac1cfa1303"),
            Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"),
            "demo-admin-001",
            "Owner",
            new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc))
    ];

    private static readonly IOptionsMonitor<DemoModeOptions> EnabledDemoModeOptions = new TestDemoModeOptionsMonitor(true);
    private static readonly IOptionsMonitor<DemoModeOptions> DisabledDemoModeOptions = new TestDemoModeOptionsMonitor(false);

    private sealed record LegacyMembershipFixture(
        Guid Id,
        Guid TenantId,
        string UserId,
        string Role,
        DateTime CreatedAtUtc);

    private sealed class TestDemoModeOptionsMonitor(bool enabled) : IOptionsMonitor<DemoModeOptions>
    {
        public DemoModeOptions CurrentValue { get; } = new() { Enabled = enabled };
        public DemoModeOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<DemoModeOptions, string?> listener) => null;
    }
}
