using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Catalog.Data.DemoData;
using SaaS.Modules.Catalog.Data.Entities;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.DemoData;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Integration.Tests;

public sealed class DemoPosFixturePostgresTests
{
    private static readonly Guid TenantId = new("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
    private static readonly Guid LocationId = new("11500000-0000-0000-0000-000000000001");
    private static readonly Guid RegisterId = new("11500000-0000-0000-0000-000000000002");
    private static readonly Guid DemoRateId = new("11200000-0000-0000-0000-000000000101");
    private static readonly Guid ExistingProductId = new("11200000-0000-0000-0000-000000000001");
    private static readonly Guid NewProductId = new("11200000-0000-0000-0000-000000000005");
    private static readonly Guid ServiceId = new("11200000-0000-0000-0000-000000000002");

    [Fact]
    public async Task Fresh_Demo_Has_A_Register_And_Priced_Products_And_Service()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var tenants = CreateTenants(connection);
        await using var catalog = CreateCatalog(connection);
        var shop = await tenants.PosShops.SingleAsync(row => row.TenantId == TenantId);
        Assert.Equal(LocationId, shop.LocationId);
        Assert.Equal("São Paulo Centro", shop.LocationName);
        Assert.Equal(RegisterId, shop.RegisterId);
        Assert.Equal("Register 1", shop.RegisterName);
        Assert.Equal("demo-owner-001", shop.InitialOwnerUserId);
        Assert.True(shop.PricesIncludeTax);

        var fixtureIds = new[] { ExistingProductId, NewProductId, ServiceId };
        var items = await catalog.CatalogItems.Include(item => item.TaxRate)
            .Where(item => item.TenantId == TenantId && fixtureIds.Contains(item.Id)).ToListAsync();
        Assert.Equal(3, items.Count);
        Assert.All(items, item =>
        {
            Assert.Equal("BRL", item.Currency);
            Assert.True(item.IsActive && item.IsAvailable);
            Assert.NotNull(item.DisplayAmount);
            Assert.Equal(DemoRateId, item.TaxRateId);
            Assert.Equal(0m, item.TaxRate?.Rate);
        });
        Assert.DoesNotContain(await catalog.CatalogItems.Where(item => item.TenantId == TenantId &&
            (item.Type == "Contract" || item.Type == "GiftCard")).ToListAsync(), item => item.TaxRateId.HasValue);
    }

    [Fact]
    public async Task Existing_Demo_Gains_A_Register_Once_And_Keeps_Explicit_Settings()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var db = CreateTenants(connection);
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.PosShops.Where(shop => shop.TenantId == TenantId).ExecuteDeleteAsync();
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();

        await new TenantsDemoManifestSeeder(db, new FixedDemoOptions(false)).SeedAsync(manifest, CancellationToken.None);
        Assert.False(await db.PosShops.AnyAsync(shop => shop.TenantId == TenantId));

        var seeder = new TenantsDemoManifestSeeder(db, new FixedDemoOptions(true));
        await seeder.SeedAsync(manifest, CancellationToken.None);
        var first = await db.PosShops.SingleAsync(shop => shop.TenantId == TenantId);
        first.LocationName = "Edited sample location";
        first.PricesIncludeTax = false;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await seeder.SeedAsync(manifest, CancellationToken.None);
        var second = await db.PosShops.SingleAsync(shop => shop.TenantId == TenantId);
        Assert.Equal(LocationId, second.LocationId);
        Assert.Equal(RegisterId, second.RegisterId);
        Assert.Equal("Edited sample location", second.LocationName);
        Assert.False(second.PricesIncludeTax);
        Assert.False(await db.PosShops.AnyAsync(shop => shop.TenantId != TenantId &&
            manifest.Tenants.Select(tenant => tenant.Id).Contains(shop.TenantId)));
    }

    [Theory]
    [InlineData("shop")]
    [InlineData("location")]
    [InlineData("register")]
    public async Task Demo_Shop_Preflight_Rejects_Configured_Collisions(string collision)
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var db = CreateTenants(connection);
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.PosShops.Where(shop => shop.TenantId == TenantId).ExecuteDeleteAsync();
        var foreignId = Guid.NewGuid();
        db.Tenants.Add(new TenantEntity
        {
            Id = foreignId, Name = "Unrelated test shop", Slug = $"pos-fixture-{foreignId:N}", Status = "Active",
            CreatedAtUtc = DateTime.UnixEpoch, UpdatedAtUtc = DateTime.UnixEpoch
        });
        var conflicting = new PosShopEntity
        {
            TenantId = collision == "shop" ? TenantId : foreignId,
            LocationId = collision == "location" ? LocationId : Guid.NewGuid(),
            LocationName = "Configured location",
            RegisterId = collision == "register" ? RegisterId : Guid.NewGuid(),
            RegisterName = "Configured register",
            InitialOwnerUserId = "local-fixture-owner"
        };
        db.PosShops.Add(conflicting);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var seeder = new TenantsDemoManifestSeeder(db, new FixedDemoOptions(true));
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.PreflightAsync(manifest, CancellationToken.None));
        var persisted = await db.PosShops.SingleAsync(shop => shop.TenantId == conflicting.TenantId);
        Assert.Equal(conflicting.LocationId, persisted.LocationId);
        Assert.Equal(conflicting.RegisterId, persisted.RegisterId);
        Assert.Equal("local-fixture-owner", persisted.InitialOwnerUserId);
    }

    [Fact]
    public async Task Existing_Demo_Gains_Default_Tax_Once_And_Keeps_Explicit_Rates_And_Unknown_Items()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var db = CreateCatalog(connection);
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.CatalogItems.Where(item => item.TenantId == TenantId && item.Id == NewProductId).ExecuteDeleteAsync();
        await RemoveDemoRateAsync(db);
        var customRateId = Guid.NewGuid();
        var unrelatedId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        db.TaxRates.AddRange(Rate(TenantId, customRateId, "Custom sample", 10.25m),
            Rate(otherTenantId, DemoRateId, "Other tenant rate", 7m));
        db.CatalogItems.Add(new CatalogItemEntity
        {
            Id = unrelatedId, TenantId = TenantId, Name = "Unrelated test item", Type = "Product",
            Currency = "BRL", DisplayAmount = 45m, IsAvailable = true, CreatedAtUtc = DateTime.UnixEpoch,
            UpdatedAtUtc = DateTime.UnixEpoch, SearchName = "unrelated test item", SearchText = "unrelated test item"
        });
        await db.SaveChangesAsync();
        await db.CatalogItems.Where(item => item.Id == ServiceId)
            .ExecuteUpdateAsync(spec => spec.SetProperty(item => item.TaxRateId, customRateId));
        var legacyVersion = await db.CatalogItems.Where(item => item.Id == ExistingProductId)
            .Select(item => item.Version).SingleAsync();
        db.ChangeTracker.Clear();

        var seeder = CreateCatalogSeeder(db);
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        for (var run = 0; run < 2; run++)
        {
            await seeder.PreflightAsync(manifest, CancellationToken.None);
            await seeder.ApplyAsync(manifest, CancellationToken.None);
        }

        var saved = await db.CatalogItems.AsNoTracking().Include(item => item.TaxRate)
            .Where(item => item.Id == ExistingProductId || item.Id == NewProductId ||
                item.Id == ServiceId || item.Id == unrelatedId)
            .ToDictionaryAsync(item => item.Id);
        Assert.Equal(DemoRateId, saved[ExistingProductId].TaxRateId);
        Assert.Equal(0m, saved[ExistingProductId].TaxRate?.Rate);
        Assert.Equal(legacyVersion + 1, saved[ExistingProductId].Version);
        Assert.Equal(DemoRateId, saved[NewProductId].TaxRateId);
        Assert.Equal(1L, saved[NewProductId].Version);
        Assert.Equal(customRateId, saved[ServiceId].TaxRateId);
        Assert.Equal(10.25m, saved[ServiceId].TaxRate?.Rate);
        Assert.Null(saved[unrelatedId].TaxRateId);
        Assert.Equal(7m, (await db.TaxRates.SingleAsync(rate => rate.Id == DemoRateId &&
            rate.TenantId == otherTenantId)).Rate);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Demo_Rate_Preflight_Rejects_Conflicting_Id_Or_Name(bool sameId)
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var db = CreateCatalog(connection);
        await using var transaction = await db.Database.BeginTransactionAsync();
        await RemoveDemoRateAsync(db);
        var id = sameId ? DemoRateId : Guid.NewGuid();
        db.TaxRates.Add(Rate(TenantId, id, "Demo zero tax", 5m));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var seeder = CreateCatalogSeeder(db);
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.PreflightAsync(manifest, CancellationToken.None));
        Assert.Equal(5m, (await db.TaxRates.SingleAsync(rate => rate.Id == id && rate.TenantId == TenantId)).Rate);
        Assert.Null((await db.CatalogItems.SingleAsync(item => item.Id == ExistingProductId)).TaxRateId);
    }

    private static TenantsDbContext CreateTenants(string connection) =>
        new(new DbContextOptionsBuilder<TenantsDbContext>().UseNpgsql(connection).Options);

    private static CatalogDbContext CreateCatalog(string connection) =>
        new(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(connection).Options);

    private static CatalogDemoManifestSeeder CreateCatalogSeeder(CatalogDbContext db)
    {
        var catalog = new CatalogDemoManifestCatalog();
        return new CatalogDemoManifestSeeder(db, catalog, new CatalogDemoManifestValidator(catalog), new FixedDemoOptions(true));
    }

    private static async Task RemoveDemoRateAsync(CatalogDbContext db)
    {
        await db.CatalogItems.Where(item => item.TenantId == TenantId && item.TaxRateId == DemoRateId)
            .ExecuteUpdateAsync(spec => spec.SetProperty(item => item.TaxRateId, (Guid?)null));
        await db.TaxRates.Where(rate => rate.TenantId == TenantId && rate.Id == DemoRateId).ExecuteDeleteAsync();
    }

    private static CatalogTaxRateEntity Rate(Guid tenantId, Guid id, string name, decimal rate) => new()
    {
        TenantId = tenantId, Id = id, Name = name, NormalizedName = name.ToUpperInvariant(), Rate = rate
    };

    private sealed class FixedDemoOptions(bool enabled) : IOptionsMonitor<DemoModeOptions>
    {
        public DemoModeOptions CurrentValue { get; } = new() { Enabled = enabled };
        public DemoModeOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<DemoModeOptions, string?> listener) => null;
    }
}
