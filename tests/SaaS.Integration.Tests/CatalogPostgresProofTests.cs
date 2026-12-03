using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using SaaS.Modules.Catalog;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Catalog.Data.DemoData;
using SaaS.Modules.Catalog.Data.Repositories;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Integration.Tests;

/// <summary>Exercises Catalog against the disposable database provisioned by the integration runner.</summary>
public sealed class CatalogPostgresProofTests
{
    [Fact]
    public async Task Disposable_Postgres_Proves_Catalog_Constraints_Search_Pagination_And_Seed_Guards()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(connectionString).Options);
        var repository = new CatalogRepository(db);
        var tenant = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");

        var accent = await repository.ListAsync(new CatalogListCriteria(tenant, CatalogItemType.GiftCard, "cafe", 1, 24), CancellationToken.None);
        var partial = await repository.ListAsync(new CatalogListCriteria(tenant, null, "auror", 1, 24), CancellationToken.None);
        var typo = await repository.ListAsync(new CatalogListCriteria(tenant, null, "cafe moido aurorra", 1, 24), CancellationToken.None);
        var foreign = await repository.ListAsync(new CatalogListCriteria(Guid.NewGuid(), null, "cafe", 1, 24), CancellationToken.None);
        Assert.Contains(accent.Items, item => item.Name == "Café Moído Aurora");
        Assert.Contains(partial.Items, item => item.Name == "Café Moído Aurora");
        Assert.Contains(typo.Items, item => item.Name == "Café Moído Aurora");
        Assert.Empty(foreign.Items);

        var now = DateTime.UtcNow;
        var nullAmount = new CatalogItem(Guid.NewGuid(), tenant, CatalogItemType.Product, "Proof null", null, null, "BRL", null, null, true, true, now, now);
        var maximumAmount = new CatalogItem(Guid.NewGuid(), tenant, CatalogItemType.Product, "Proof maximum", null, CatalogItemRules.MaximumDisplayAmount, "BRL", null, null, true, true, now, now);
        var maximumText = maximumAmount with { Id = Guid.NewGuid(), Name = new string('n', CatalogItemRules.MaximumNameLength), Description = new string('d', CatalogItemRules.MaximumDescriptionLength), ImageUrl = new string('i', CatalogItemRules.MaximumImageUrlLength), Metadata = new string('m', CatalogItemRules.MaximumMetadataLength) };
        await repository.AddAsync(nullAmount, CancellationToken.None);
        await repository.AddAsync(maximumAmount, CancellationToken.None);
        await repository.AddAsync(maximumText, CancellationToken.None);
        var updated = await repository.UpdateAsync(maximumAmount with { Name = "Proof maximum updated", UpdatedAtUtc = now.AddMinutes(1) }, CancellationToken.None);
        Assert.Equal("Proof maximum updated", (await repository.GetByIdAsync(tenant, updated.Id, CancellationToken.None))!.Name);
        await repository.ArchiveAsync(tenant, updated.Id, now.AddMinutes(2), CancellationToken.None);
        Assert.Null(await repository.GetByIdAsync(tenant, updated.Id, CancellationToken.None));

        var tieFirst = new CatalogItem(Guid.Parse("10000000-0000-0000-0000-000000000001"), tenant, CatalogItemType.Product, "Tie proof", null, 10m, "BRL", null, null, true, true, now, now);
        var tieSecond = tieFirst with { Id = Guid.Parse("20000000-0000-0000-0000-000000000002") };
        await repository.AddAsync(tieSecond, CancellationToken.None);
        await repository.AddAsync(tieFirst, CancellationToken.None);
        var rankedFirst = await repository.ListAsync(new CatalogListCriteria(tenant, null, "tie", 1, 1), CancellationToken.None);
        var rankedSecond = await repository.ListAsync(new CatalogListCriteria(tenant, null, "tie", 2, 1), CancellationToken.None);
        Assert.Equal(tieFirst.Id, rankedFirst.Items.Single().Id);
        Assert.Equal(tieSecond.Id, rankedSecond.Items.Single().Id);

        await AssertDatabaseRejectsAsync(db, "INSERT INTO catalog_items (id, tenant_id, type, name, currency, is_available, is_active, search_text, search_name, created_at_utc, updated_at_utc, display_amount) VALUES ('90000000-0000-0000-0000-000000000001', @tenant, 'Unknown', 'invalid type', 'BRL', TRUE, TRUE, 'invalid type', 'invalid type', now(), now(), 1);");
        await AssertDatabaseRejectsAsync(db, "INSERT INTO catalog_items (id, tenant_id, type, name, currency, is_available, is_active, search_text, search_name, created_at_utc, updated_at_utc, display_amount) VALUES ('90000000-0000-0000-0000-000000000002', @tenant, 'Product', 'negative', 'BRL', TRUE, TRUE, 'negative', 'negative', now(), now(), -0.01);");
        await AssertDatabaseRejectsAsync(db, "INSERT INTO catalog_items (id, tenant_id, type, name, currency, is_available, is_active, search_text, search_name, created_at_utc, updated_at_utc, display_amount) VALUES ('90000000-0000-0000-0000-000000000003', @tenant, 'Product', 'over', 'BRL', TRUE, TRUE, 'over', 'over', now(), now(), 1000000.01);");
        await AssertDatabaseRejectsAsync(db, "INSERT INTO catalog_items (id, tenant_id, type, name, currency, is_available, is_active, search_text, search_name, created_at_utc, updated_at_utc) VALUES ('90000000-0000-0000-0000-000000000004', @tenant, 'Product', ' ', 'BRL', TRUE, TRUE, 'empty', 'empty', now(), now());");
        await AssertDatabaseRejectsAsync(db, "INSERT INTO catalog_items (id, tenant_id, type, name, currency, is_available, is_active, search_text, search_name, created_at_utc, updated_at_utc) VALUES ('90000000-0000-0000-0000-000000000005', @tenant, 'Product', 'currency', 'brl', TRUE, TRUE, 'currency', 'currency', now(), now());");
        await AssertDatabaseRejectsAsync(db, "INSERT INTO catalog_items (id, tenant_id, type, name, currency, description, is_available, is_active, search_text, search_name, created_at_utc, updated_at_utc) VALUES ('90000000-0000-0000-0000-000000000006', @tenant, 'Product', 'empty description', 'BRL', '', TRUE, TRUE, 'empty description', 'empty description', now(), now());");
        await AssertDatabaseRejectsAsync(db, "INSERT INTO catalog_items (id, tenant_id, type, name, currency, metadata, is_available, is_active, search_text, search_name, created_at_utc, updated_at_utc) VALUES ('90000000-0000-0000-0000-000000000007', @tenant, 'Product', 'long metadata', 'BRL', repeat('m', 501), TRUE, TRUE, 'long metadata', 'long metadata', now(), now());");

        await using var demoOffDb = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(connectionString).Options);
        var demoOffSeeder = new CatalogDemoManifestSeeder(demoOffDb, new CatalogDemoManifestCatalog(), new CatalogDemoManifestValidator(new CatalogDemoManifestCatalog()), new FixedDemoOptions(false));
        var disabledManifest = new PublishedDemoManifest([], [], [], [], []);
        await demoOffSeeder.PreflightAsync(disabledManifest, CancellationToken.None);
        await demoOffSeeder.ApplyAsync(disabledManifest, CancellationToken.None);
        Assert.False(demoOffDb.ChangeTracker.HasChanges());
    }

    private static async Task AssertDatabaseRejectsAsync(CatalogDbContext db, string sql)
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.Add(new NpgsqlParameter("tenant", Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201")));
            var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
            Assert.True(exception.SqlState is PostgresErrorCodes.CheckViolation or PostgresErrorCodes.StringDataRightTruncation, exception.SqlState);
        }
        finally { await connection.CloseAsync(); }
    }

    private sealed class FixedDemoOptions(bool enabled) : IOptionsMonitor<DemoModeOptions>
    {
        public DemoModeOptions CurrentValue { get; } = new() { Enabled = enabled };
        public DemoModeOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<DemoModeOptions, string?> listener) => null;
    }
}
