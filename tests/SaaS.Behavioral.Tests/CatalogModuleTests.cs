using Ardalis.Result;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Catalog;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Catalog.Data.DemoData;
using SaaS.Modules.Catalog.Data.Entities;
using SaaS.Modules.Catalog.Data.Mappers;
using SaaS.Modules.Catalog.Data.Repositories;
using SaaS.Modules.Catalog.ListCatalog;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration.DemoData;
using SaaS.Shared.Constants;

namespace SaaS.Behavioral.Tests;

public sealed class CatalogModuleTests
{
    [Fact]
    public async Task Empty_Category_List_Is_Tenant_Active_And_Stably_Paginated()
    {
        var tenant = Guid.NewGuid();
        await using var db = CreateContext();
        db.CatalogItems.AddRange(
            Entity(Guid.Parse("00000000-0000-0000-0000-000000000002"), tenant, "A", active: true),
            Entity(Guid.Parse("00000000-0000-0000-0000-000000000001"), tenant, "A", active: true),
            Entity(Guid.NewGuid(), tenant, "Invisible", active: false),
            Entity(Guid.NewGuid(), Guid.NewGuid(), "Other tenant", active: true));
        await db.SaveChangesAsync();
        var repository = new CatalogRepository(db);

        var first = await repository.ListAsync(new CatalogListCriteria(tenant, CatalogItemType.Product, null, 1, 1), CancellationToken.None);
        var second = await repository.ListAsync(new CatalogListCriteria(tenant, CatalogItemType.Product, null, 2, 1), CancellationToken.None);

        Assert.Equal("A", first.Items.Single().Name);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000000001"), first.Items.Single().Id);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000000002"), second.Items.Single().Id);
        Assert.Equal(2, first.TotalCount);
        Assert.Equal(CatalogViewMode.Grid, first.DefaultView);
    }

    [Fact]
    public async Task Repository_Mutations_Are_Immediately_Visible_And_Archive_Hides_Item()
    {
        var tenant = Guid.NewGuid();
        await using var db = CreateContext();
        var repository = new CatalogRepository(db);
        var item = Model(Guid.NewGuid(), tenant, "Café Aurora");

        await repository.AddAsync(item, CancellationToken.None);
        var updated = await repository.UpdateAsync(item with { Name = "Café Aurora Especial", UpdatedAtUtc = item.UpdatedAtUtc.AddMinutes(1) }, CancellationToken.None);
        var visible = await repository.GetByIdAsync(tenant, updated.Id, CancellationToken.None);
        await repository.ArchiveAsync(tenant, updated.Id, updated.UpdatedAtUtc.AddMinutes(1), CancellationToken.None);

        Assert.Equal("Café Aurora Especial", visible!.Name);
        Assert.Null(await repository.GetByIdAsync(tenant, updated.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Handler_Derives_Tenant_From_Authority_And_Has_No_Forged_Tenant_Input()
    {
        var expectedTenant = Guid.NewGuid();
        var repository = new RecordingRepository();
        var handler = new ListCatalogHandler(repository, new FixedTenantAccessService(expectedTenant));

        var result = await handler.Handle(new ListCatalogQuery("Product", null, 1, 24), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedTenant, repository.Criteria!.TenantId);
        Assert.DoesNotContain(typeof(ListCatalogRequest).GetProperties(), property => property.Name.Contains("Tenant", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(ResultStatus.Unauthorized)]
    [InlineData(ResultStatus.Forbidden)]
    [InlineData(ResultStatus.NotFound)]
    public async Task Handler_Maps_NonSuccess_Tenant_Access_Without_Querying_Catalog(ResultStatus status)
    {
        var repository = new RecordingRepository();
        var handler = new ListCatalogHandler(repository, new FailingTenantAccessService(status));
        var result = await handler.Handle(new ListCatalogQuery(null, null, 1, 24), CancellationToken.None);
        Assert.Equal(status, result.Status);
        Assert.Null(repository.Criteria);
    }

    [Fact]
    public async Task Handler_Validates_Category_And_Page_Bounds()
    {
        var handler = new ListCatalogHandler(new RecordingRepository(), new FixedTenantAccessService(Guid.NewGuid()));
        var typeResult = await handler.Handle(new ListCatalogQuery("TenantAdmin", null, 1, 24), CancellationToken.None);
        var numericTypeResult = await handler.Handle(new ListCatalogQuery("99", null, 1, 24), CancellationToken.None);
        var pageResult = await handler.Handle(new ListCatalogQuery(null, null, 0, 24), CancellationToken.None);
        var pageSizeResult = await handler.Handle(new ListCatalogQuery(null, null, 1, 49), CancellationToken.None);
        var searchResult = await handler.Handle(new ListCatalogQuery(null, new string('x', 161), 1, 24), CancellationToken.None);
        Assert.Equal(ResultStatus.Invalid, typeResult.Status);
        Assert.Equal(ResultStatus.Invalid, numericTypeResult.Status);
        Assert.Equal(ResultStatus.Invalid, pageResult.Status);
        Assert.Equal(ResultStatus.Invalid, pageSizeResult.Status);
        Assert.Equal(ResultStatus.Invalid, searchResult.Status);
    }

    [Fact]
    public async Task Endpoint_Allows_Development_Debug_Identity_And_Leaves_Tenant_Access_To_The_Handler()
    {
        const string debugUserId = "catalog-development-user";
        var allowedTenantId = Guid.NewGuid();
        var deniedTenantId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        await using var factory = new AuthWebApplicationFactory(environmentName: "Development");
        using var client = factory.CreateHttpsClient();
        using (var scope = factory.Services.CreateScope())
        {
            var tenants = scope.ServiceProvider.GetRequiredService<TenantsDbContext>();
            var memberships = scope.ServiceProvider.GetRequiredService<MembershipsDbContext>();
            var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            await tenants.Database.EnsureCreatedAsync();
            await memberships.Database.EnsureCreatedAsync();
            await catalog.Database.EnsureCreatedAsync();
            tenants.Tenants.AddRange(
                new TenantEntity { Id = allowedTenantId, Name = "Allowed", Slug = "allowed", Status = TenantStatus.Active.ToString(), CreatedAtUtc = now, UpdatedAtUtc = now },
                new TenantEntity { Id = deniedTenantId, Name = "Denied", Slug = "denied", Status = TenantStatus.Active.ToString(), CreatedAtUtc = now, UpdatedAtUtc = now });
            memberships.Memberships.Add(new MembershipEntity
            {
                Id = Guid.NewGuid(), TenantId = allowedTenantId, UserId = debugUserId,
                Role = MembershipRole.Member.ToString(), Status = MembershipStatus.Active.ToString(),
                CreatedAtUtc = now, UpdatedAtUtc = now
            });
            await tenants.SaveChangesAsync();
            await memberships.SaveChangesAsync();
        }

        using var allowed = CatalogRequest(allowedTenantId, debugUserId);
        using var allowedResponse = await client.SendAsync(allowed);
        Assert.Equal(HttpStatusCode.OK, allowedResponse.StatusCode);
        Assert.Equal("grid", (await allowedResponse.Content.ReadFromJsonAsync<ListCatalogResponse>())!.DefaultView);

        using var anonymous = CatalogRequest(allowedTenantId);
        using var anonymousResponse = await client.SendAsync(anonymous);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
        Assert.Null(anonymousResponse.Headers.Location);

        using var denied = CatalogRequest(deniedTenantId, debugUserId);
        using var deniedResponse = await client.SendAsync(denied);
        Assert.Equal(HttpStatusCode.Forbidden, deniedResponse.StatusCode);

        static HttpRequestMessage CatalogRequest(Guid tenantId, string? userId = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/catalog");
            request.Headers.Add(HeaderNames.TenantId, tenantId.ToString("D"));
            if (userId is not null)
            {
                request.Headers.Add(HeaderNames.DebugUserId, userId);
                request.Headers.Add(HeaderNames.DebugPlatformRole, PlatformRole.User.ToString());
            }
            return request;
        }
    }

    [Theory]
    [InlineData("Product", CatalogItemType.Product)]
    [InlineData("product", CatalogItemType.Product)]
    [InlineData("SERVICE", CatalogItemType.Service)]
    [InlineData("Contract", CatalogItemType.Contract)]
    [InlineData("giftcard", CatalogItemType.GiftCard)]
    public void Type_Parser_Accepts_Only_Exact_CaseInsensitive_Wire_Values(string value, CatalogItemType expected)
    {
        Assert.True(CatalogItemTypeParser.TryParse(value, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("99")]
    [InlineData("Product ")]
    [InlineData("Product,Service")]
    [InlineData("")]
    public void Type_Parser_Rejects_Numeric_And_Malformed_Values(string value) =>
        Assert.False(CatalogItemTypeParser.TryParse(value, out _));

    [Fact]
    public void Mapper_Fails_Closed_For_Unknown_Persisted_Type()
    {
        var entity = Entity(Guid.NewGuid(), Guid.NewGuid(), "Corrupt", active: true);
        entity.Type = "99";
        Assert.Throws<InvalidOperationException>(() => CatalogItemDataMapper.ToModel(entity));
    }

    [Fact]
    public async Task Repository_Rejects_Invalid_Type_And_Display_Amount_Before_Persistence()
    {
        await using var db = CreateContext();
        var repository = new CatalogRepository(db);
        var valid = Model(Guid.NewGuid(), Guid.NewGuid(), "Valid");
        await Assert.ThrowsAsync<ArgumentException>(() => repository.AddAsync(valid with { Type = (CatalogItemType)99 }, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => repository.AddAsync(valid with { DisplayAmount = -0.01m }, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => repository.AddAsync(valid with { DisplayAmount = CatalogItemRules.MaximumDisplayAmount + 0.01m }, CancellationToken.None));
        await repository.AddAsync(valid with { DisplayAmount = null }, CancellationToken.None);
        await repository.AddAsync(valid with { Id = Guid.NewGuid(), DisplayAmount = CatalogItemRules.MaximumDisplayAmount }, CancellationToken.None);
        Assert.Equal(2, await db.CatalogItems.CountAsync());
    }

    [Fact]
    public void Embedded_Manifest_Is_Fictitious_And_Has_All_Catalog_Types()
    {
        var manifest = new CatalogDemoManifestCatalog().Load();
        Assert.Equal(12, manifest.Items.Count);
        Assert.Equal(Enum.GetValues<CatalogItemType>().Order(), manifest.Items.Select(item => item.Type).Distinct().Order());
        Assert.Equal(9, manifest.Items.Count(item => item.Type == CatalogItemType.Product));
        Assert.All(manifest.Items, item => Assert.Equal("BRL", item.Currency));
    }

    [Fact]
    public async Task Demo_Validator_Fails_Closed_For_Missing_Tenant()
    {
        var validator = new CatalogDemoManifestValidator(new CatalogDemoManifestCatalog());
        await Assert.ThrowsAsync<PublishedDemoManifestValidationException>(() => validator.ValidateAsync(new PublishedDemoManifest([], [], [], [], []), CancellationToken.None));
    }

    [Fact]
    public void Demo_Manifest_Rejects_Duplicate_And_Numeric_Type()
    {
        const string numericType = """{"schemaVersion":"1","items":[{"id":"00000000-0000-0000-0000-000000000001","tenantId":"00000000-0000-0000-0000-000000000002","type":"99","name":"Invalid","displayAmount":1,"currency":"BRL","isAvailable":true,"createdAtUtc":"2026-01-01T00:00:00Z","updatedAtUtc":"2026-01-01T00:00:00Z"}]}""";
        const string duplicate = """{"schemaVersion":"1","items":[{"id":"00000000-0000-0000-0000-000000000001","tenantId":"00000000-0000-0000-0000-000000000002","type":"Product","name":"One","displayAmount":1,"currency":"BRL","isAvailable":true,"createdAtUtc":"2026-01-01T00:00:00Z","updatedAtUtc":"2026-01-01T00:00:00Z"},{"id":"00000000-0000-0000-0000-000000000001","tenantId":"00000000-0000-0000-0000-000000000002","type":"Product","name":"Two","displayAmount":1,"currency":"BRL","isAvailable":true,"createdAtUtc":"2026-01-01T00:00:00Z","updatedAtUtc":"2026-01-01T00:00:00Z"}]}""";
        Assert.Throws<PublishedDemoManifestValidationException>(() => CatalogDemoManifestCatalog.Parse("test", numericType));
        Assert.Throws<PublishedDemoManifestValidationException>(() => CatalogDemoManifestCatalog.Parse("test", duplicate));
    }

    [Fact]
    public void Demo_Manifest_Accepts_CaseInsensitive_Supported_Type()
    {
        const string valid = """{"schemaVersion":"1","items":[{"id":"00000000-0000-0000-0000-000000000001","tenantId":"00000000-0000-0000-0000-000000000002","type":"gIfTcArD","name":"Valid","displayAmount":0,"currency":"BRL","isAvailable":true,"createdAtUtc":"2026-01-01T00:00:00Z","updatedAtUtc":"2026-01-01T00:00:00Z"}]}""";
        Assert.Equal(CatalogItemType.GiftCard, CatalogDemoManifestCatalog.Parse("test", valid).Items.Single().Type);
    }

    [Fact]
    public void Item_Rules_Enforce_Trimmed_Required_Optional_And_Currency_Bounds()
    {
        var valid = Model(Guid.NewGuid(), Guid.NewGuid(), new string('n', CatalogItemRules.MaximumNameLength)) with
        {
            Description = new string('d', CatalogItemRules.MaximumDescriptionLength),
            ImageUrl = new string('i', CatalogItemRules.MaximumImageUrlLength),
            Metadata = new string('m', CatalogItemRules.MaximumMetadataLength)
        };
        Assert.Empty(CatalogItemRules.Validate(valid));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { Name = " " }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { Name = " name" }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { Currency = "brl" }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { Currency = "BR" }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { Description = "" }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { ImageUrl = " " }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { Metadata = new string('m', CatalogItemRules.MaximumMetadataLength + 1) }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { Description = new string('d', CatalogItemRules.MaximumDescriptionLength + 1) }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { ImageUrl = new string('i', CatalogItemRules.MaximumImageUrlLength + 1) }));
        Assert.NotEmpty(CatalogItemRules.Validate(valid with { Name = new string('n', CatalogItemRules.MaximumNameLength + 1) }));
    }

    [Fact]
    public void Manifest_Field_Invariant_Failure_Fails_Before_Seeder_Apply()
    {
        const string invalid = """{"schemaVersion":"1","items":[{"id":"00000000-0000-0000-0000-000000000001","tenantId":"00000000-0000-0000-0000-000000000002","type":"Product","name":" ","description":"","displayAmount":1,"currency":"brl","metadata":" ","isAvailable":true,"createdAtUtc":"2026-01-01T00:00:00Z","updatedAtUtc":"2026-01-01T00:00:00Z"}]}""";
        Assert.Throws<PublishedDemoManifestValidationException>(() => CatalogDemoManifestCatalog.Parse("test", invalid));
    }

    [Fact]
    public async Task Invalid_Catalog_Preflight_Performs_No_Apply_Or_Write()
    {
        await using var db = CreateContext();
        var tenant = Guid.NewGuid();
        var invalidCatalog = new FixedCatalogDemoManifestCatalog(new CatalogDemoManifest([
            new PublishedDemoCatalogItem(Guid.NewGuid(), tenant, CatalogItemType.Product, " ", null, 1m, "BRL", null, null, true, DateTime.UnixEpoch, DateTime.UnixEpoch)
        ]));
        var seeder = new CatalogDemoManifestSeeder(db, invalidCatalog, new CatalogDemoManifestValidator(invalidCatalog), new FixedDemoOptions(true));
        var manifest = new PublishedDemoManifest([], [], [new PublishedDemoTenant(tenant, "Tenant", "tenant", "Active", DateTime.UnixEpoch, DateTime.UnixEpoch)], [], []);
        await Assert.ThrowsAsync<ArgumentException>(() => seeder.PreflightAsync(manifest, CancellationToken.None));
        Assert.Empty(await db.CatalogItems.ToListAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.ApplyAsync(manifest, CancellationToken.None));
        Assert.Empty(await db.CatalogItems.ToListAsync());
    }

    [Fact]
    public async Task Demo_Seeder_Is_Idempotent_Rejects_Ownership_Conflict_And_Is_ZeroWrite_When_Demo_Is_Disabled()
    {
        await using var db = CreateContext();
        var catalog = new CatalogDemoManifestCatalog();
        var validator = new CatalogDemoManifestValidator(catalog);
        var activeTenants = catalog.Load().Items.Select(item => item.TenantId).Distinct().Select(id => new PublishedDemoTenant(id, "Tenant", "tenant", "Active", DateTime.UnixEpoch, DateTime.UnixEpoch)).ToArray();
        var manifest = new PublishedDemoManifest([], [], activeTenants, [], []);
        var enabled = new CatalogDemoManifestSeeder(db, catalog, validator, new FixedDemoOptions(true));
        await enabled.PreflightAsync(manifest, CancellationToken.None);
        await enabled.ApplyAsync(manifest, CancellationToken.None);
        await enabled.PreflightAsync(manifest, CancellationToken.None);
        await enabled.ApplyAsync(manifest, CancellationToken.None);
        Assert.Equal(catalog.Load().Items.Count, await db.CatalogItems.CountAsync());

        var disabled = new CatalogDemoManifestSeeder(db, catalog, validator, new FixedDemoOptions(false));
        await disabled.PreflightAsync(manifest, CancellationToken.None);
        await disabled.ApplyAsync(manifest, CancellationToken.None);
        Assert.False(db.ChangeTracker.HasChanges());

        var existing = await db.CatalogItems.FirstAsync();
        existing.TenantId = Guid.NewGuid();
        await db.SaveChangesAsync();
        var conflicting = new CatalogDemoManifestSeeder(db, catalog, validator, new FixedDemoOptions(true));
        await Assert.ThrowsAsync<InvalidOperationException>(() => conflicting.PreflightAsync(manifest, CancellationToken.None));
    }

    private static CatalogDbContext CreateContext() => new(new DbContextOptionsBuilder<CatalogDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private static CatalogItem Model(Guid id, Guid tenantId, string name) => new(id, tenantId, CatalogItemType.Product, name, null, 20m, "BRL", null, null, true, true, DateTime.UnixEpoch, DateTime.UnixEpoch);
    private static CatalogItemEntity Entity(Guid id, Guid tenantId, string name, bool active) => CatalogItemDataMapper.ToEntity(Model(id, tenantId, name) with { IsActive = active });

    private sealed class FixedTenantAccessService(Guid tenantId) : ITenantAccessService
    {
        public Task<Result<TenantAccessContext>> GetRequiredAsync(TenantAccessRequirement requirement, CancellationToken cancellationToken) => Task.FromResult(Result<TenantAccessContext>.Success(new TenantAccessContext(tenantId, "Tenant", "tenant", TenantStatus.Active, "user", PlatformRole.User, MembershipRole.Member, TenantResolutionSource.Header)));
    }
    private sealed class RecordingRepository : ICatalogRepository
    {
        public CatalogListCriteria? Criteria { get; private set; }
        public Task<CatalogListPage> ListAsync(CatalogListCriteria criteria, CancellationToken cancellationToken) { Criteria = criteria; return Task.FromResult(new CatalogListPage([], criteria.Page, criteria.PageSize, 0, CatalogViewMode.Grid)); }
        public Task<CatalogItem?> GetByIdAsync(Guid tenantId, Guid itemId, CancellationToken cancellationToken) => Task.FromResult<CatalogItem?>(null);
        public Task<CatalogItem> AddAsync(CatalogItem item, CancellationToken cancellationToken) => Task.FromResult(item);
        public Task<CatalogItem> UpdateAsync(CatalogItem item, CancellationToken cancellationToken) => Task.FromResult(item);
        public Task<CatalogItem?> ArchiveAsync(Guid tenantId, Guid itemId, DateTime archivedAtUtc, CancellationToken cancellationToken) => Task.FromResult<CatalogItem?>(null);
    }
    private sealed class FailingTenantAccessService(ResultStatus status) : ITenantAccessService
    {
        public Task<Result<TenantAccessContext>> GetRequiredAsync(TenantAccessRequirement requirement, CancellationToken cancellationToken) => Task.FromResult(status switch
        {
            ResultStatus.Unauthorized => Result<TenantAccessContext>.Unauthorized(),
            ResultStatus.Forbidden => Result<TenantAccessContext>.Forbidden(),
            ResultStatus.NotFound => Result<TenantAccessContext>.NotFound(),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        });
    }
    private sealed class FixedDemoOptions(bool enabled) : IOptionsMonitor<SaaS.Shared.Configuration.DemoModeOptions>
    {
        public SaaS.Shared.Configuration.DemoModeOptions CurrentValue { get; } = new() { Enabled = enabled };
        public SaaS.Shared.Configuration.DemoModeOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<SaaS.Shared.Configuration.DemoModeOptions, string?> listener) => null;
    }
    private sealed class FixedCatalogDemoManifestCatalog(CatalogDemoManifest manifest) : ICatalogDemoManifestCatalog
    {
        public CatalogDemoManifest Load() => manifest;
    }
}
