using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Audit.Data;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Catalog;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Catalog.Data.Repositories;
using SaaS.Modules.Catalog.ListCatalog;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Constants;

namespace SaaS.Integration.Tests;

public sealed class CatalogManagementPostgresTests
{
    private const string TaxRates = "/api/catalog/tax-rates";
    private const string Items = "/api/catalog/manage/items";

    [Fact]
    public async Task Shop_managers_register_rate_and_items_and_sell_uses_the_shops_price_mode()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var factory = new CatalogWebApplicationFactory(connectionString);
        var exclusive = await CreateShopAsync(factory.Services, pricesIncludeTax: false, MembershipRole.Owner);
        var inclusive = await CreateShopAsync(factory.Services, pricesIncludeTax: true, MembershipRole.Admin);
        var cashier = await CreateAccountAsync(factory.Services, exclusive.TenantId, MembershipRole.Member);
        using var owner = Client(factory, exclusive);
        using var admin = Client(factory, inclusive);
        using var member = Client(factory, new(exclusive.TenantId, cashier));
        using var anonymous = Client(factory, null);
        using var otherTenant = Client(factory, exclusive with { TenantId = inclusive.TenantId });

        owner.DefaultRequestHeaders.Add("X-Correlation-ID", "catalog-owner-proof");
        var exclusiveRate = await CreateRateAsync(owner);
        var inclusiveRate = await CreateRateAsync(admin);
        using var duplicateRate = await owner.PostAsJsonAsync(TaxRates, new { Name = "  SAMPLE TAX ", Rate = 2m });
        Assert.Equal(HttpStatusCode.Conflict, duplicateRate.StatusCode);
        using var badPrecision = await owner.PostAsJsonAsync(TaxRates, new { Name = "Extra precision", Rate = 1.12345m });
        await AssertInvalidFieldAsync(badPrecision, "rate");
        var zeroRate = await CreateRateAsync(owner, 0m, "Exempt");

        var product = new ItemInput("Product", "Holiday gift set", 100m, exclusiveRate, "Proof brand", 10, null, "gift", "#fce7f3",
            RequestId: Guid.NewGuid());
        using var badPrice = await owner.PostAsJsonAsync(Items, product with { Price = 1.001m });
        await AssertInvalidFieldAsync(badPrice, "price");
        using var highPayable = await owner.PostAsJsonAsync(Items, product with { Price = 1_000_000m });
        await AssertInvalidFieldAsync(highPayable, "price");
        using var foreignRate = await owner.PostAsJsonAsync(Items, product with { TaxRateId = inclusiveRate });
        await AssertInvalidFieldAsync(foreignRate, "taxRateId");
        using var wrongKind = await owner.PostAsJsonAsync(Items, product with { Type = "GiftCard" });
        await AssertInvalidFieldAsync(wrongKind, "type");

        var saved = await CreateItemAsync(owner, product);
        Assert.Equal(100m, saved.Price);
        Assert.Equal(110m, saved.PayablePrice);
        Assert.Equal("gift", saved.Icon);
        var inclusiveSaved = await CreateItemAsync(admin, product with { Name = "Inclusive gift set", TaxRateId = inclusiveRate });
        Assert.Equal(100m, inclusiveSaved.PayablePrice);
        var cent = await CreateItemAsync(owner, product with { Name = "Midpoint example", Price = 0.05m, Brand = null });
        Assert.Equal(0.06m, cent.PayablePrice);
        var service = await CreateItemAsync(owner, new("Service", "Gift wrapping", 10m, zeroRate,
            null, null, 15, "service", "#e0f2fe"));
        Assert.Equal(10m, service.PayablePrice);
        Assert.Equal(15, service.DurationMinutes);

        var sellA = await ReadSellAsync(member, "Proof brand");
        var item = Assert.Single(sellA.Items);
        Assert.Equal(saved.Id, item.Id);
        Assert.Equal(110m, item.DisplayAmount);
        Assert.Equal(10, item.StockQuantity);
        Assert.Equal(100m, Assert.Single((await ReadSellAsync(admin, "Inclusive gift set")).Items).DisplayAmount);
        var managedProducts = await owner.GetFromJsonAsync<JsonElement>("/api/catalog/manage?type=Product&search=Gift");
        Assert.All(managedProducts.GetProperty("items").EnumerateArray(),
            record => Assert.Equal("Product", record.GetProperty("type").GetString()));
        Assert.DoesNotContain(managedProducts.GetProperty("items").EnumerateArray(), record => record.GetProperty("id").GetGuid() == service.Id);

        using var rejectedMember = await member.PostAsJsonAsync(Items, product with { Name = "Forbidden item" });
        using var rejectedRate = await member.PostAsJsonAsync(TaxRates, new { Name = "Forbidden rate", Rate = 3m });
        using var rejectedForeign = await otherTenant.PostAsJsonAsync(Items, product);
        using var rejectedAnonymous = await anonymous.PostAsJsonAsync(Items, product);
        using var foreignArchive = await admin.DeleteAsync($"{Items}/{saved.Id}?expectedVersion={saved.Version}");
        Assert.Equal(HttpStatusCode.Forbidden, rejectedMember.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rejectedRate.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rejectedForeign.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, rejectedAnonymous.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignArchive.StatusCode);

        var assisted = new PlatformAccessContext("observed-support-user", exclusive.UserId, PlatformRole.Support, PlatformRole.User,
            Guid.NewGuid(), exclusive.TenantId);
        await using (var assistedFactory = new CatalogWebApplicationFactory(connectionString, assisted))
        using (var assistedClient = Client(assistedFactory, exclusive))
        using (var assistedWrite = await assistedClient.PostAsJsonAsync(Items, product with { Name = "Assisted denial" }))
        {
            Assert.Equal(HttpStatusCode.Forbidden, assistedWrite.StatusCode);
        }

        var updatedInput = product with { Name = "Winter gift set", Price = 120m, ExpectedVersion = saved.Version };
        var writes = await Task.WhenAll(
            owner.PutAsJsonAsync($"{Items}/{saved.Id}", updatedInput),
            owner.PutAsJsonAsync($"{Items}/{saved.Id}", updatedInput));
        CatalogSnapshot updated;
        using (writes[0])
        using (writes[1])
        {
            updated = await Assert.Single(writes, result => result.StatusCode == HttpStatusCode.OK)
                .Content.ReadFromJsonAsync<CatalogSnapshot>() ?? throw new InvalidOperationException("Catalog update response missing.");
            Assert.Single(writes, result => result.StatusCode == HttpStatusCode.Conflict);
        }
        Assert.Equal(saved.Version + 1, updated.Version);
        Assert.Equal(132m, updated.PayablePrice);
        Assert.Equal("Winter gift set", Assert.Single((await ReadSellAsync(owner, "Proof brand")).Items).Name);
        using var staleArchive = await owner.DeleteAsync($"{Items}/{saved.Id}?expectedVersion={saved.Version}");
        Assert.Equal(HttpStatusCode.Conflict, staleArchive.StatusCode);
        using var archived = await owner.DeleteAsync($"{Items}/{saved.Id}?expectedVersion={updated.Version}");
        Assert.Equal(HttpStatusCode.NoContent, archived.StatusCode);
        Assert.Empty((await ReadSellAsync(owner, "Proof brand")).Items);
        Assert.Empty((await ReadSellAsync(owner, "Forbidden item")).Items);
        Assert.Empty((await ReadSellAsync(owner, "Assisted denial")).Items);

        await using var scope = factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var persisted = await catalog.CatalogItems.AsNoTracking().SingleAsync(entry => entry.Id == saved.Id);
        Assert.False(persisted.IsActive);
        Assert.Equal(120m, persisted.DisplayAmount);
        Assert.Equal(exclusiveRate, persisted.TaxRateId);
        Assert.Equal(updated.Version + 1, persisted.Version);
        Assert.Equal(2, await catalog.TaxRates.CountAsync(rate => rate.TenantId == exclusive.TenantId));
        var audit = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
        var actions = await audit.AuditEvents.AsNoTracking()
            .Where(entry => entry.TenantId == exclusive.TenantId && entry.CorrelationId == "catalog-owner-proof")
            .Select(entry => entry.Action).ToListAsync();
        Assert.Equal(2, actions.Count(action => action == AuditActions.CatalogTaxRateRegistered));
        Assert.Equal(3, actions.Count(action => action == AuditActions.CatalogItemCreated));
        Assert.Single(actions, action => action == AuditActions.CatalogItemUpdated);
        Assert.Single(actions, action => action == AuditActions.CatalogItemArchived);
    }

    [Fact]
    public async Task Catalog_management_denies_platform_roles_even_with_tenant_manager_membership()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var factory = new CatalogWebApplicationFactory(connectionString);
        var owner = await CreateShopAsync(factory.Services, pricesIncludeTax: false, MembershipRole.Owner);
        using var ownerClient = Client(factory, owner);
        var rate = await CreateRateAsync(ownerClient);
        var item = new ItemInput("Product", "Role boundary proof", 10m, rate, null, 1, null, "product", "#e0f2fe",
            RequestId: Guid.NewGuid());

        var tenantAdmin = await CreateAccountAsync(factory.Services, owner.TenantId, MembershipRole.Admin);
        using var allowed = Client(factory, new(owner.TenantId, tenantAdmin));
        using var allowedRead = await allowed.GetAsync("/api/catalog/manage?type=Product");
        Assert.Equal(HttpStatusCode.OK, allowedRead.StatusCode);

        foreach (var role in new[] { PlatformRole.Support, PlatformRole.Admin })
        {
            var userId = await CreateAccountAsync(factory.Services, owner.TenantId, MembershipRole.Admin, platformRole: role);
            using var matchingRole = Client(factory, new(owner.TenantId, userId), role);
            using var staleRole = Client(factory, new(owner.TenantId, userId));
            foreach (var client in new[] { matchingRole, staleRole })
            {
                using var read = await client.GetAsync("/api/catalog/manage?type=Product");
                using var rates = await client.GetAsync(TaxRates);
                using var write = await client.PostAsJsonAsync(Items, item);
                using var createRate = await client.PostAsJsonAsync(TaxRates, new { Name = "Role boundary proof", Rate = 10m });
                Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, rates.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, createRate.StatusCode);
            }
        }

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        Assert.False(await database.CatalogItems.AnyAsync(entry => entry.TenantId == owner.TenantId));
        Assert.Equal(1, await database.TaxRates.CountAsync(entry => entry.TenantId == owner.TenantId));
        await CreateItemAsync(allowed, item);
        Assert.Equal(1, await database.CatalogItems.CountAsync(entry => entry.TenantId == owner.TenantId));
    }

    [Fact]
    public async Task Retrying_catalog_creation_reuses_the_saved_item_and_writes_one_audit_event()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var factory = new CatalogWebApplicationFactory(connectionString);
        var shop = await CreateShopAsync(factory.Services, pricesIncludeTax: false, MembershipRole.Owner);
        var other = await CreateShopAsync(factory.Services, pricesIncludeTax: true, MembershipRole.Owner);
        using var manager = Client(factory, shop);
        using var foreignManager = Client(factory, other);
        var rate = await CreateRateAsync(manager);
        var foreignRate = await CreateRateAsync(foreignManager);
        const string correlation = "catalog-create-replay-proof";
        manager.DefaultRequestHeaders.Add("X-Correlation-ID", correlation);

        var requestId = Guid.NewGuid();
        var entry = new ItemInput("Product", "Repeatable item", 40m, rate, "Sample brand", 2, null, "gift", "#fce7f3",
            RequestId: requestId);
        using var missingIntent = await manager.PostAsJsonAsync(Items, entry with { RequestId = Guid.Empty });
        await AssertInvalidFieldAsync(missingIntent, "requestId");

        var results = await Task.WhenAll(manager.PostAsJsonAsync(Items, entry), manager.PostAsJsonAsync(Items, entry));
        using (results[0])
        using (results[1])
        {
            var first = Assert.Single(results, result => result.StatusCode == HttpStatusCode.Created);
            var replay = Assert.Single(results, result => result.StatusCode == HttpStatusCode.OK);
            var stored = await first.Content.ReadFromJsonAsync<CatalogSnapshot>();
            Assert.Equal(requestId, stored!.Id);
            Assert.Equal(stored, await replay.Content.ReadFromJsonAsync<CatalogSnapshot>());
        }

        using var retry = await manager.PostAsJsonAsync(Items, entry with { Name = "  Repeatable item " });
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal(requestId, (await retry.Content.ReadFromJsonAsync<CatalogSnapshot>())!.Id);
        using var changed = await manager.PostAsJsonAsync(Items, entry with { Price = 41m });
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        using var foreign = await foreignManager.PostAsJsonAsync(Items, entry with { TaxRateId = foreignRate });
        Assert.Equal(HttpStatusCode.Conflict, foreign.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var audit = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
        Assert.Single(await catalog.CatalogItems.AsNoTracking().Where(item => item.TenantId == shop.TenantId).ToListAsync());
        var creationEvents = audit.AuditEvents.AsNoTracking().Where(e => e.TenantId == shop.TenantId &&
            e.CorrelationId == correlation && e.Action == AuditActions.CatalogItemCreated);
        Assert.Equal(1, await creationEvents.CountAsync());
        Assert.Equal(40m, await catalog.CatalogItems.Where(item => item.Id == requestId).Select(item => item.DisplayAmount).SingleAsync());

        var sameName = await CreateItemAsync(manager, entry);
        Assert.NotEqual(requestId, sameName.Id);
        Assert.Equal(2, await creationEvents.CountAsync());
        using var archive = await manager.DeleteAsync($"{Items}/{requestId}?expectedVersion=1");
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);
        using var archivedReplay = await manager.PostAsJsonAsync(Items, entry);
        Assert.Equal(HttpStatusCode.Conflict, archivedReplay.StatusCode);
        Assert.Equal(2, await creationEvents.CountAsync());
    }

    [Fact]
    public async Task Populated_catalog_upgrades_without_repricing_legacy_rows_and_rejects_a_foreign_rate_reference()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        var schema = $"catalog_upgrade_{Guid.NewGuid():N}";
        await using var master = new NpgsqlConnection(connectionString);
        await master.OpenAsync();
        await using (var createSchema = new NpgsqlCommand("CREATE SCHEMA " + schema, master))
            await createSchema.ExecuteNonQueryAsync();

        var upgradeConnection = new NpgsqlConnectionStringBuilder(connectionString) { SearchPath = $"{schema},public" };
        await using var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(upgradeConnection.ConnectionString, options => options.MigrationsHistoryTable("__EFMigrationsHistory_Catalog", schema))
            .Options);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20260822013406_InitialCatalog");
        var tenantId = Guid.NewGuid();
        var otherTenant = Guid.NewGuid();
        var legacyPrice = Guid.NewGuid();
        var legacyNull = Guid.NewGuid();
        var withdrawn = Guid.NewGuid();
        var rateId = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO catalog_items (id, tenant_id, type, name, display_amount, currency, is_active, is_available,
                search_text, search_name, created_at_utc, updated_at_utc)
            VALUES ({legacyPrice}, {tenantId}, 'Product', 'Legacy USD', 25.50, 'USD', true, true, 'legacy usd', 'legacy usd', now(), now()),
                ({legacyNull}, {tenantId}, 'Product', 'Legacy no price', NULL, 'BRL', true, true, 'legacy no price', 'legacy no price', now(), now()),
                ({withdrawn}, {tenantId}, 'Product', 'Legacy withdrawn', 10.00, 'BRL', false, false, 'legacy withdrawn', 'legacy withdrawn', now(), now());
            """);
        await migrator.MigrateAsync();

        var repository = new CatalogRepository(db);
        var result = await repository.ListAsync(new CatalogListCriteria(tenantId, CatalogItemType.Product, null, 1, 10), CancellationToken.None);
        Assert.Equal(2, result.TotalCount);
        var foreignCurrency = Assert.Single(result.Items, entry => entry.Id == legacyPrice);
        Assert.Equal("USD", foreignCurrency.Currency);
        Assert.Equal(25.50m, foreignCurrency.DisplayAmount);
        Assert.Null(foreignCurrency.TaxRateId);
        Assert.Equal(1, foreignCurrency.Version);
        Assert.Null(Assert.Single(result.Items, entry => entry.Id == legacyNull).DisplayAmount);
        var managed = await repository.ListAsync(new CatalogListCriteria(tenantId, CatalogItemType.Product, "legacy", 1, 10,
            Management: true), CancellationToken.None);
        Assert.Equal(legacyNull, Assert.Single(managed.Items).Id);

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO catalog_tax_rates(tenant_id, id, name, normalized_name, rate)
            VALUES ({otherTenant}, {rateId}, 'Foreign tax', 'FOREIGN TAX', 10.00);
            """);
        var rejected = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE catalog_items SET display_amount = 100, tax_rate_id = {rateId} WHERE id = {legacyNull};
            """));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, rejected.SqlState);
        Assert.Null((await repository.GetByIdAsync(tenantId, legacyNull, CancellationToken.None))!.TaxRateId);
    }

    private static async Task<Guid> CreateRateAsync(HttpClient client, decimal rate = 10m, string name = "Sample tax")
    {
        using var response = await client.PostAsJsonAsync(TaxRates, new { Name = name, Rate = rate });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<CatalogSnapshot> CreateItemAsync(HttpClient client, ItemInput input)
    {
        using var response = await client.PostAsJsonAsync(Items, input with { RequestId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CatalogSnapshot>())!;
    }

    private static async Task AssertInvalidFieldAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(json.GetProperty("errors").GetProperty(field).EnumerateArray());
    }

    private static async Task<ListCatalogResponse> ReadSellAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<ListCatalogResponse>($"/api/catalog?search={Uri.EscapeDataString(query)}"))!;

    private static async Task<ShopIdentity> CreateShopAsync(IServiceProvider services, bool pricesIncludeTax, MembershipRole role)
    {
        var tenantId = Guid.NewGuid();
        await using var scope = services.CreateAsyncScope();
        var tenants = scope.ServiceProvider.GetRequiredService<TenantsDbContext>();
        var now = DateTime.UtcNow;
        var ownerId = await CreateAccountAsync(services, tenantId, role, withMembership: false);
        tenants.Tenants.Add(new TenantEntity
        {
            Id = tenantId, Name = "Catalog test shop", Slug = $"catalog-test-{tenantId:N}",
            Status = TenantStatus.Active.ToString(), CreatedAtUtc = now, UpdatedAtUtc = now
        });
        tenants.PosShops.Add(new PosShopEntity
        {
            TenantId = tenantId, RegisterId = Guid.NewGuid(), RegisterName = "Register 1", LocationId = Guid.NewGuid(),
            LocationName = "São Paulo", PricesIncludeTax = pricesIncludeTax, InitialOwnerUserId = ownerId
        });
        await tenants.SaveChangesAsync();
        await AddMembershipAsync(scope.ServiceProvider, tenantId, ownerId, role);
        return new(tenantId, ownerId);
    }

    private static async Task<string> CreateAccountAsync(IServiceProvider services, Guid tenantId, MembershipRole role,
        bool withMembership = true, PlatformRole platformRole = PlatformRole.User)
    {
        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUserEntity>>();
        var userId = Guid.NewGuid().ToString("N");
        var email = $"catalog-{userId}@example.test";
        var account = new AuthUserEntity
        {
            Id = userId, UserName = email, Email = email, EmailConfirmed = true,
            Status = AuthAccountStatus.Active, DisplayName = "Catalog test account"
        };
        var created = await users.CreateAsync(account);
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Code)));
        if (platformRole != PlatformRole.User)
        {
            var assigned = await users.AddToRoleAsync(account, platformRole.ToString());
            Assert.True(assigned.Succeeded, string.Join(", ", assigned.Errors.Select(error => error.Code)));
        }
        if (withMembership)
            await AddMembershipAsync(scope.ServiceProvider, tenantId, userId, role);
        return userId;
    }

    private static async Task AddMembershipAsync(IServiceProvider services, Guid tenantId, string userId, MembershipRole role)
    {
        var memberships = services.GetRequiredService<MembershipsDbContext>();
        var now = DateTime.UtcNow;
        memberships.Memberships.Add(new MembershipEntity
        {
            Id = Guid.NewGuid(), TenantId = tenantId, UserId = userId, Role = role.ToString(),
            Status = MembershipStatus.Active.ToString(), CreatedAtUtc = now, UpdatedAtUtc = now
        });
        await memberships.SaveChangesAsync();
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory, ShopIdentity? identity,
        PlatformRole platformRole = PlatformRole.User)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false
        });
        if (identity is not null)
        {
            client.DefaultRequestHeaders.Add(HeaderNames.TenantId, identity.TenantId.ToString("D"));
            client.DefaultRequestHeaders.Add(HeaderNames.DebugUserId, identity.UserId);
            client.DefaultRequestHeaders.Add(HeaderNames.DebugPlatformRole, platformRole.ToString());
        }
        return client;
    }

    private sealed record ShopIdentity(Guid TenantId, string UserId);
    private sealed record ItemInput(string Type, string Name, decimal Price, Guid TaxRateId, string? Brand,
        int? StockQuantity, int? DurationMinutes, string Icon, string TileColor, long? ExpectedVersion = null, Guid RequestId = default);
    private sealed record CatalogSnapshot(Guid Id, decimal Price, decimal PayablePrice, string Icon, int? DurationMinutes, long Version);
    private sealed record FixedPlatformAccess(PlatformAccessContext Current) : IPlatformAccessAccessor;

    private sealed class CatalogWebApplicationFactory(string connectionString, PlatformAccessContext? assisted = null)
        : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.UseEnvironment(Environments.Development)
                .ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = connectionString,
                    ["Application:ApplyMigrationsOnStartup"] = "false",
                    ["Application:SeedReferenceData"] = "false",
                    [DemoModeOptions.EnabledKey] = "false",
                    [DemoModeOptions.PasswordKey] = string.Empty,
                    ["Authentication:Issuer"] = "https://localhost/",
                    ["Tenancy:HeaderName"] = HeaderNames.TenantId,
                    ["Deployment:DataProtectionKeysPath"] = string.Empty,
                    ["Email:Provider"] = "Disabled",
                    ["POSTHOG_PROJECT_TOKEN"] = string.Empty,
                    ["POSTHOG_HOST"] = string.Empty
                }));
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider());
            if (assisted is not null)
                builder.ConfigureTestServices(services => services.AddSingleton<IPlatformAccessAccessor>(new FixedPlatformAccess(assisted)));
        }
    }
}
