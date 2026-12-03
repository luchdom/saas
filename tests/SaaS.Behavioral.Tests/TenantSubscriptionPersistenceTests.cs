using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Options;
using SaaS.Modules.Billing;
using SaaS.Modules.Billing.Data;
using SaaS.Modules.Billing.Data.Configurations;
using SaaS.Modules.Billing.Data.DemoData;
using SaaS.Modules.Billing.Data.Entities;
using SaaS.Modules.Billing.Data.Mappers;
using SaaS.Modules.Billing.Data.Repositories;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Behavioral.Tests;

public sealed class TenantSubscriptionPersistenceTests
{
    [Theory]
    [InlineData(TenantSubscriptionStatus.Incomplete, true)]
    [InlineData(TenantSubscriptionStatus.Trialing, true)]
    [InlineData(TenantSubscriptionStatus.Active, true)]
    [InlineData(TenantSubscriptionStatus.PastDue, true)]
    [InlineData(TenantSubscriptionStatus.Paused, true)]
    [InlineData(TenantSubscriptionStatus.Unpaid, true)]
    [InlineData(TenantSubscriptionStatus.Canceled, false)]
    public void Lifecycle_Defines_Currentness(TenantSubscriptionStatus status, bool expected) =>
        Assert.Equal(expected, CreateModel(Guid.NewGuid(), status).IsCurrent);

    [Fact]
    public void Mapper_RoundTrips_And_Fails_Closed_For_Unknown_Values()
    {
        var model = CreateModel(Guid.NewGuid(), TenantSubscriptionStatus.PastDue) with
        {
            Provider = SubscriptionProvider.Stripe,
            ExternalCustomerId = "cus_123",
            ExternalSubscriptionId = "sub_123"
        };

        var roundTrip = TenantSubscriptionDataMapper.ToModel(TenantSubscriptionDataMapper.ToEntity(model));
        Assert.Equal(model, roundTrip);

        var unknown = TenantSubscriptionDataMapper.ToEntity(model);
        unknown.Provider = "future";
        unknown.Status = "future";
        var safe = TenantSubscriptionDataMapper.ToModel(unknown);
        Assert.Equal(SubscriptionProvider.Local, safe.Provider);
        Assert.Equal(TenantSubscriptionStatus.Canceled, safe.Status);
    }

    [Fact]
    public void Model_Contains_PostgreSql_Uniqueness_And_Period_Guards()
    {
        using var db = CreateContext();
        var entity = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(TenantSubscriptionEntity))!;
        var indexes = entity.GetIndexes().ToList();

        Assert.Contains(indexes, x => x.IsUnique && x.Properties.Select(p => p.Name).SequenceEqual(["TenantId"]) && x.GetFilter() == TenantSubscriptionEntityConfiguration.CurrentFilter);
        Assert.Contains(indexes, x => x.IsUnique && x.Properties.Select(p => p.Name).SequenceEqual(["Provider", "ExternalSubscriptionId"]) && x.GetFilter() == TenantSubscriptionEntityConfiguration.ProviderReferenceFilter);
        Assert.Contains(entity.GetCheckConstraints(), x => x.Sql == TenantSubscriptionEntityConfiguration.PeriodConstraint);
    }

    [Fact]
    public async Task Repository_Is_Tenant_Scoped_And_Provider_Free()
    {
        await using var db = CreateContext();
        var repository = new TenantSubscriptionRepository(db);
        var tenantId = Guid.NewGuid();
        var added = await repository.AddAsync(CreateModel(tenantId, TenantSubscriptionStatus.Trialing), CancellationToken.None);

        Assert.Null(added.ExternalCustomerId);
        Assert.Null(await repository.GetCurrentAsync(Guid.NewGuid(), CancellationToken.None));
        Assert.Null(await repository.UpdateAsync(Guid.NewGuid(), added, CancellationToken.None));

        var active = added with { Status = TenantSubscriptionStatus.Active, UpdatedAtUtc = added.UpdatedAtUtc.AddMinutes(1) };
        Assert.Equal(TenantSubscriptionStatus.Active, (await repository.UpdateAsync(tenantId, active, CancellationToken.None))!.Status);
        var canceled = active with { Status = TenantSubscriptionStatus.Canceled, UpdatedAtUtc = active.UpdatedAtUtc.AddMinutes(1) };
        await repository.UpdateAsync(tenantId, canceled, CancellationToken.None);
        Assert.Null(await repository.GetCurrentAsync(tenantId, CancellationToken.None));
    }

    [Fact]
    public async Task Demo_Manifest_Seed_Is_Deterministic_And_Idempotent()
    {
        await using var db = CreateContext();
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        var seeder = new BillingDemoManifestSeeder(db, new TestDemoModeOptionsMonitor());
        await seeder.SeedAsync(manifest, CancellationToken.None);
        await seeder.SeedAsync(manifest, CancellationToken.None);

        var seed = Assert.Single(await db.TenantSubscriptions.AsNoTracking().ToListAsync());
        Assert.Equal(Assert.Single(manifest.Subscriptions).Id, seed.Id);
        Assert.Equal(Assert.Single(manifest.Subscriptions).TenantId, seed.TenantId);
        Assert.Null(seed.ExternalSubscriptionId);
    }

    [Fact]
    public void Invalid_Periods_Are_Rejected_Before_Persistence()
    {
        var invalid = CreateModel(Guid.NewGuid(), TenantSubscriptionStatus.Active) with { CurrentPeriodEndUtc = null };
        Assert.Throws<ArgumentException>(invalid.Validate);
    }

    private static BillingDbContext CreateContext() => new(
        new DbContextOptionsBuilder<BillingDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static TenantSubscription CreateModel(Guid tenantId, TenantSubscriptionStatus status)
    {
        var now = new DateTime(2026, 7, 29, 0, 0, 0, DateTimeKind.Utc);
        return new TenantSubscription(Guid.NewGuid(), tenantId, SubscriptionProvider.Local, null, null, "starter", status,
            now, now.AddMonths(1), false, now, now);
    }

    private sealed class TestDemoModeOptionsMonitor : IOptionsMonitor<DemoModeOptions>
    {
        public DemoModeOptions CurrentValue { get; } = new() { Enabled = true };
        public DemoModeOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<DemoModeOptions, string?> listener) => null;
    }
}
