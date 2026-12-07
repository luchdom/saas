using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Audit.Data;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Customers;
using SaaS.Modules.Customers.Data;
using SaaS.Modules.Customers.Data.DemoData;
using SaaS.Modules.Customers.Data.Entities;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;
using SaaS.Shared.Constants;

namespace SaaS.Integration.Tests;

public sealed class CustomerDirectoryPostgresTests
{
    private const string Clients = "/api/clients";
    private const string RedirectUri = "http://127.0.0.1:3000/auth/callback";

    [Fact]
    public async Task Clients_require_bearer_authority_and_keep_customer_identity_and_contact_search_tenant_scoped()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var factory = new PeopleWebApplicationFactory(connectionString);
        var a = await CreateTenantAsync(factory.Services);
        var b = await CreateTenantAsync(factory.Services);
        var ownerAccount = await CreateAccountAsync(factory.Services, a, MembershipRole.Owner);
        var cashierAccount = await CreateAccountAsync(factory.Services, a, MembershipRole.Member);
        var otherAccount = await CreateAccountAsync(factory.Services, b, MembershipRole.Admin);
        var supportAccount = await CreateAccountAsync(factory.Services, a, MembershipRole.Owner, PlatformRole.Support);

        using var owner = await SignInAsync(factory, ownerAccount, a);
        using var cashier = await SignInAsync(factory, cashierAccount, a);
        using var other = await SignInAsync(factory, otherAccount, b);
        using var support = await SignInAsync(factory, supportAccount, a);
        using var cookieOnly = await SignInAsync(factory, cashierAccount, a, sendBearer: false);
        using var headerOnly = NewClient(factory, a);
        headerOnly.DefaultRequestHeaders.Add(HeaderNames.DebugUserId, cashierAccount.UserId);
        headerOnly.DefaultRequestHeaders.Add(HeaderNames.DebugPlatformRole, PlatformRole.User.ToString());

        using var cookieDenied = await cookieOnly.GetAsync(Clients);
        using var headerDenied = await headerOnly.GetAsync(Clients);
        using var privilegedDenied = await support.GetAsync(Clients);
        Assert.Equal(HttpStatusCode.Unauthorized, cookieDenied.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, headerDenied.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, privilegedDenied.StatusCode);

        const string correlation = "customer-directory-proof";
        cashier.DefaultRequestHeaders.Add("X-Correlation-ID", correlation);
        var intent = Guid.NewGuid();
        var entry = new RegisterInput(intent, "  Pat Example  ");
        var concurrent = await Task.WhenAll(cashier.PostAsJsonAsync(Clients, entry), cashier.PostAsJsonAsync(Clients, entry));
        CustomerResponse created;
        using (concurrent[0])
        using (concurrent[1])
        {
            created = await Read<CustomerResponse>(Assert.Single(concurrent, result => result.StatusCode == HttpStatusCode.Created));
            var retried = await Read<CustomerResponse>(Assert.Single(concurrent, result => result.StatusCode == HttpStatusCode.OK));
            Assert.Equal(created, retried);
        }
        Assert.Equal(intent, created.Id);
        Assert.Equal("Pat Example", created.FullName);
        Assert.Equal("New", created.Tag);
        Assert.Equal("#db2777", created.AvatarColor);
        Assert.Null(created.Email);
        Assert.Null(created.Phone);

        using var changed = await cashier.PostAsJsonAsync(Clients, entry with { FullName = "Changed content" });
        using var invalid = await cashier.PostAsJsonAsync(Clients, entry with { RequestId = Guid.NewGuid(), FullName = " " });
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.True((await Read<JsonElement>(invalid)).GetProperty("errors").TryGetProperty("fullName", out _));
        using var invalidOptional = await cashier.PostAsJsonAsync(Clients, entry with
        {
            RequestId = Guid.NewGuid(), Email = "bad contact", Phone = new string('1', 65), AvatarColor = "#123456", Tag = "Owner"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidOptional.StatusCode);
        var fieldErrors = (await Read<JsonElement>(invalidOptional)).GetProperty("errors");
        Assert.All(new[] { "email", "phone", "avatarColor", "tag" }, field => Assert.True(fieldErrors.TryGetProperty(field, out _)));

        var duplicate = entry with
        {
            RequestId = Guid.NewGuid(), FullName = "Pat Example", Email = "sample@example.test", Phone = "+1 (202) 555-0134",
            AvatarColor = "#7c3aed", Tag = "VIP"
        };
        using (var second = await cashier.PostAsJsonAsync(Clients, duplicate))
            Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var list = await ListAsync(cashier, Clients, "pat example", pageSize: 1);
        Assert.Equal(2, list.GetProperty("pagination").GetProperty("totalCount").GetInt32());
        var first = Assert.Single(list.GetProperty("items").EnumerateArray());
        var secondPage = await ListAsync(cashier, Clients, "pat example", page: 2, pageSize: 1);
        Assert.NotEqual(first.GetProperty("id").GetGuid(), Assert.Single(secondPage.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        var phoneFound = await ListAsync(cashier, Clients, "2025550134");
        Assert.Equal(duplicate.RequestId, Assert.Single(phoneFound.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        var literal = await ListAsync(cashier, Clients, "%_");
        Assert.Empty(literal.GetProperty("items").EnumerateArray());
        var tagSearch = await ListAsync(cashier, Clients + "/picker", "vip");
        var option = Assert.Single(tagSearch.GetProperty("items").EnumerateArray());
        Assert.Equal(duplicate.RequestId, option.GetProperty("id").GetGuid());
        Assert.False(option.TryGetProperty("phone", out _));
        Assert.False(option.TryGetProperty("version", out _));
        Assert.Equal("sample@example.test", option.GetProperty("email").GetString());
        Assert.Empty((await ListAsync(cashier, Clients + "/picker", "2025550134")).GetProperty("items").EnumerateArray());
        Assert.Single((await ListAsync(cashier, Clients + "/picker", "SAMPLE@EXAMPLE")).GetProperty("items").EnumerateArray());

        using var foreign = await other.GetAsync($"{Clients}/picker/{intent}");
        using var cannotArchive = await cashier.DeleteAsync($"{Clients}/{intent}?expectedVersion=1");
        using var forgedShop = new HttpRequestMessage(HttpMethod.Get, Clients);
        forgedShop.Headers.Add(HeaderNames.TenantId, b.ToString());
        using var otherShop = await cashier.SendAsync(forgedShop);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, cannotArchive.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, otherShop.StatusCode);
        using var independentForeign = await other.PostAsJsonAsync(Clients, entry with { FullName = "Different shop" });
        Assert.Equal(HttpStatusCode.Created, independentForeign.StatusCode);

        var update = new { FullName = "New name", Email = "updated@example.test", ExpectedVersion = created.Version };
        using var saved = await cashier.PutAsJsonAsync($"{Clients}/{intent}", update);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(created.Version + 1, (await Read<CustomerResponse>(saved)).Version);
        using var old = await cashier.PutAsJsonAsync($"{Clients}/{intent}", update);
        Assert.Equal(HttpStatusCode.Conflict, old.StatusCode);
        using var renamed = await cashier.GetAsync($"{Clients}/picker/{intent}");
        Assert.Equal("New name", (await Read<CustomerPickerResponse>(renamed)).FullName);
        using var staleArchive = await owner.DeleteAsync($"{Clients}/{intent}?expectedVersion={created.Version}");
        Assert.Equal(HttpStatusCode.Conflict, staleArchive.StatusCode);
        using var archived = await owner.DeleteAsync($"{Clients}/{intent}?expectedVersion={created.Version + 1}");
        Assert.Equal(HttpStatusCode.NoContent, archived.StatusCode);
        using var archivedDirect = await cashier.GetAsync($"{Clients}/{intent}");
        using var archivedPicker = await cashier.GetAsync($"{Clients}/picker/{intent}");
        using var archivedReplay = await cashier.PostAsJsonAsync(Clients, entry);
        Assert.Equal(HttpStatusCode.NotFound, archivedDirect.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, archivedPicker.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, archivedReplay.StatusCode);
        Assert.Empty((await ListAsync(cashier, Clients, "updated@example")).GetProperty("items").EnumerateArray());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CustomersDbContext>();
        var retained = await db.Customers.Where(item => item.TenantId == a && item.Id == intent).SingleAsync();
        Assert.NotNull(retained.ArchivedAtUtc);
        Assert.True(await db.Customers.AnyAsync(item => item.TenantId == b && item.Id == intent && item.ArchivedAtUtc == null));
        var audit = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
        Assert.Equal(2, await audit.AuditEvents.CountAsync(record => record.TenantId == a &&
            record.CorrelationId == correlation && record.Action == AuditActions.CustomerCreated));
        Assert.Equal(1, await audit.AuditEvents.CountAsync(record => record.TenantId == a && record.Action == AuditActions.CustomerUpdated));
        var archiveAudit = await audit.AuditEvents.Where(record => record.TenantId == a && record.Action == AuditActions.CustomerArchived).SingleAsync();
        Assert.Equal(ownerAccount.UserId, archiveAudit.ActorUserId);
        Assert.Null(archiveAudit.TargetUserId);
        Assert.Null(archiveAudit.Reason);
    }

    [Fact]
    public async Task Customers_embedded_manifest_is_strict_and_demo_seed_is_scoped_and_repeatable()
    {
        Assert.Throws<PublishedDemoManifestValidationException>(() =>
            CustomersDemoManifestCatalog.Parse("""{"schemaVersion":"1","schemaVersion":"1","customers":[]}"""));
        Assert.Throws<PublishedDemoManifestValidationException>(() =>
            CustomersDemoManifestCatalog.Parse("""{"schemaVersion":"1","unknown":true,"customers":[]}"""));
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var db = new CustomersDbContext(new DbContextOptionsBuilder<CustomersDbContext>().UseNpgsql(connectionString).Options);
        var catalog = new CustomersDemoManifestCatalog();
        var validator = new CustomersDemoManifestValidator(catalog);
        var otherTenantId = Guid.NewGuid();
        var target = catalog.Load().Customers[0];
        var unrelated = new CustomerEntity
        {
            TenantId = otherTenantId, Id = target.Id, FullName = "Independent profile", AvatarColor = "#db2777", Tag = "New",
            CreatedAtUtc = DateTimeOffset.UnixEpoch, UpdatedAtUtc = DateTimeOffset.UnixEpoch
        };
        db.Customers.Add(unrelated);
        await db.SaveChangesAsync();

        var missing = new PublishedDemoManifest([], [], [], [], []);
        await Assert.ThrowsAsync<PublishedDemoManifestValidationException>(() =>
            validator.ValidateAsync(missing, CancellationToken.None));

        var tenants = catalog.Load().Customers.Select(customer => customer.TenantId).Distinct().Select(id =>
            new PublishedDemoTenant(id, "Fictional venue", $"fixture-{id:N}", "Active", DateTime.UnixEpoch, DateTime.UnixEpoch)).ToArray();
        var manifest = new PublishedDemoManifest([], [], tenants, [], []);
        var disabled = new CustomersDemoManifestSeeder(db, catalog, validator, new DemoOptions(false));
        await disabled.PreflightAsync(missing, CancellationToken.None);
        await disabled.ApplyAsync(missing, CancellationToken.None);
        Assert.False(db.ChangeTracker.HasChanges());

        var changed = await db.Customers.SingleAsync(item => item.TenantId == target.TenantId && item.Id == target.Id);
        changed.FullName = "Changed locally";
        changed.Version++;
        await db.SaveChangesAsync();
        var previousVersion = changed.Version;
        var enabled = new CustomersDemoManifestSeeder(db, catalog, validator, new DemoOptions(true));
        await enabled.PreflightAsync(manifest, CancellationToken.None);
        await enabled.ApplyAsync(manifest, CancellationToken.None);
        Assert.Equal(target.FullName, changed.FullName);
        Assert.Equal(previousVersion + 1, changed.Version);
        await enabled.PreflightAsync(manifest, CancellationToken.None);
        await enabled.ApplyAsync(manifest, CancellationToken.None);
        Assert.Equal(previousVersion + 1, changed.Version);
        var untouched = await db.Customers.AsNoTracking().SingleAsync(item => item.TenantId == otherTenantId && item.Id == target.Id);
        Assert.Equal("Independent profile", untouched.FullName);
        Assert.Equal(DateTimeOffset.UnixEpoch, untouched.CreatedAtUtc);
        Assert.Equal(1, untouched.Version);

        var originalCreation = changed.CreatedAtUtc;
        try
        {
            changed.CreatedAtUtc = originalCreation.AddMinutes(-1);
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                enabled.PreflightAsync(manifest, CancellationToken.None));
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                enabled.ApplyAsync(manifest, CancellationToken.None));
        }
        finally
        {
            changed.CreatedAtUtc = originalCreation;
            await db.SaveChangesAsync();
        }
    }

    private static async Task<T> Read<T>(HttpResponseMessage response) where T : notnull =>
        await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("Expected JSON content.");

    private static async Task<JsonElement> ListAsync(HttpClient client, string path, string search, int page = 1, int pageSize = 24)
    {
        using var response = await client.GetAsync(QueryHelpers.AddQueryString(path, new Dictionary<string, string?>
        {
            ["search"] = search, ["page"] = page.ToString(), ["pageSize"] = pageSize.ToString()
        }));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Read<JsonElement>(response);
    }

    private static async Task<Guid> CreateTenantAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var tenants = scope.ServiceProvider.GetRequiredService<TenantsDbContext>();
        var id = Guid.NewGuid();
        tenants.Tenants.Add(new TenantEntity { Id = id, Name = "People proof", Slug = $"people-{id:N}",
            Status = "Active", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow });
        await tenants.SaveChangesAsync();
        return id;
    }

    private static async Task<FixtureAccount> CreateAccountAsync(IServiceProvider services, Guid tenantId, MembershipRole role,
        PlatformRole platformRole = PlatformRole.User)
    {
        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUserEntity>>();
        var id = Guid.NewGuid().ToString("N");
        var email = $"customer-test-{id}@example.test";
        var password = $"LocalProof-A8!{Guid.NewGuid():N}";
        var user = new AuthUserEntity { Id = id, UserName = email, Email = email, EmailConfirmed = true, Status = AuthAccountStatus.Active,
            DisplayName = "Customer proof operator" };
        Assert.True((await users.CreateAsync(user, password)).Succeeded);
        if (platformRole != PlatformRole.User)
            Assert.True((await users.AddToRoleAsync(user, platformRole.ToString())).Succeeded);

        var memberships = scope.ServiceProvider.GetRequiredService<MembershipsDbContext>();
        memberships.Memberships.Add(new MembershipEntity { Id = Guid.NewGuid(), TenantId = tenantId, UserId = id, Role = role.ToString(),
            Status = "Active", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow });
        await memberships.SaveChangesAsync();
        return new(id, email, password);
    }

    private static HttpClient NewClient(WebApplicationFactory<Program> factory, Guid tenantId)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true
        });
        client.DefaultRequestHeaders.Add(HeaderNames.TenantId, tenantId.ToString());
        return client;
    }

    private static async Task<HttpClient> SignInAsync(WebApplicationFactory<Program> factory, FixtureAccount account, Guid tenantId,
        bool sendBearer = true)
    {
        var client = NewClient(factory, tenantId);
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(40));
        var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var authorizePath = QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = "saas-web", ["redirect_uri"] = RedirectUri, ["response_type"] = "code",
            ["scope"] = "openid profile email", ["code_challenge"] = challenge, ["code_challenge_method"] = "S256",
            ["state"] = Guid.NewGuid().ToString("N"), ["nonce"] = Guid.NewGuid().ToString("N")
        });

        using var challengeResponse = await client.GetAsync(authorizePath);
        Assert.Equal(HttpStatusCode.Redirect, challengeResponse.StatusCode);
        var html = await client.GetStringAsync(challengeResponse.Headers.Location);
        using var login = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Hidden(html, "__RequestVerificationToken"),
            ["ReturnUrl"] = Hidden(html, "ReturnUrl"), ["Input.Email"] = account.Email, ["Input.Password"] = account.Password
        }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        if (sendBearer)
        {
            using var authorized = await client.GetAsync(login.Headers.Location);
            var code = Assert.Single(QueryHelpers.ParseQuery(authorized.Headers.Location!.Query)["code"]);
            using var exchanged = await client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code", ["client_id"] = "saas-web", ["redirect_uri"] = RedirectUri,
                ["code"] = code!, ["code_verifier"] = verifier
            }));
            Assert.Equal(HttpStatusCode.OK, exchanged.StatusCode);
            client.DefaultRequestHeaders.Authorization = new("Bearer", (await Read<JsonElement>(exchanged)).GetProperty("access_token").GetString());
        }
        return client;
    }

    private static string Hidden(string html, string name)
    {
        var match = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*value=\"([^\"]*)\"[^>]*>", RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"Hidden field {name} is required.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private sealed record RegisterInput(Guid RequestId, string FullName, string? Email = null, string? Phone = null,
        string? AvatarColor = null, string? Tag = null);
    private sealed record FixtureAccount(string UserId, string Email, string Password)
    {
        public override string ToString() => GetType().ToString();
    }

    private sealed class DemoOptions(bool enabled) : IOptionsMonitor<DemoModeOptions>
    {
        public DemoModeOptions CurrentValue { get; } = new() { Enabled = enabled };
        public DemoModeOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<DemoModeOptions, string?> listener) => null;
    }

    private sealed class PeopleWebApplicationFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder) =>
            base.CreateHost(builder.UseEnvironment(Environments.Development)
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
                })));

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.ConfigureServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider());
    }
}
