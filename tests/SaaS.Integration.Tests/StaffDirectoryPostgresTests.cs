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
using Npgsql;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Audit.Data;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Staff.Data;
using SaaS.Modules.Staff.Data.DemoData;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;
using SaaS.Shared.Constants;

namespace SaaS.Integration.Tests;

public sealed class StaffDirectoryPostgresTests
{
    private const string RedirectUri = "http://127.0.0.1:3000/auth/callback";

    [Fact]
    public async Task Staff_directory_preserves_private_contacts_and_audits_versioned_writes()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("tasks");
        await using var app = new StaffWebApplicationFactory(connectionString);
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var staff = services.GetRequiredService<StaffDbContext>();
        Assert.True(staff.Database.IsNpgsql());
        Assert.False(staff.Database.HasPendingModelChanges());
        await services.GetRequiredService<OpenIddictSeeder>().SeedAsync(CancellationToken.None);

        var firstTenant = await AddTenantAsync(services);
        var otherTenant = await AddTenantAsync(services);
        var manager = await AddUserAsync(services, firstTenant, MembershipRole.Owner);
        await AddMembershipAsync(services, otherTenant, manager.Id, MembershipRole.Admin);
        var cashier = await AddUserAsync(services, firstTenant, MembershipRole.Member);
        using var managerClient = Client(app, firstTenant, cookies: true);
        using var cashierClient = Client(app, firstTenant, cookies: true);
        using var debugOnly = Client(app, firstTenant, cookies: false);

        debugOnly.DefaultRequestHeaders.Add(HeaderNames.DebugUserId, manager.Id);
        debugOnly.DefaultRequestHeaders.Add(HeaderNames.DebugPlatformRole, PlatformRole.User.ToString());
        await CheckAsync(debugOnly.GetAsync("/api/staff"), HttpStatusCode.Unauthorized);
        await CheckAsync(debugOnly.GetAsync("/api/staff/picker"), HttpStatusCode.Unauthorized);

        var managerToken = await LoginAsync(managerClient, manager);
        await CheckAsync(managerClient.GetAsync("/api/staff"), HttpStatusCode.Unauthorized);
        managerClient.DefaultRequestHeaders.Authorization = new("Bearer", managerToken);
        cashierClient.DefaultRequestHeaders.Authorization = new("Bearer", await LoginAsync(cashierClient, cashier));
        await CheckAsync(cashierClient.GetAsync("/api/staff"), HttpStatusCode.Forbidden);

        var id = Guid.NewGuid();
        var create = new
        {
            requestId = id,
            fullName = "Alex Studio",
            title = "Service 100%",
            email = "staff@example.test",
            phone = "+55 (11) 5555-0100",
            avatarColor = "#2563EB"
        };
        await CheckAsync(cashierClient.PostAsJsonAsync("/api/staff", create), HttpStatusCode.Forbidden);
        await CheckAsync(managerClient.PostAsJsonAsync("/api/staff", new { requestId = Guid.NewGuid(), fullName = "" }),
            HttpStatusCode.BadRequest);

        var created = await JsonAsync(managerClient.PostAsJsonAsync("/api/staff", create), HttpStatusCode.Created);
        Assert.Equal(id, created.GetProperty("id").GetGuid());
        Assert.Equal("staff@example.test", created.GetProperty("email").GetString());
        Assert.Equal("#2563eb", created.GetProperty("avatarColor").GetString());
        Assert.Equal(1, created.GetProperty("version").GetInt64());
        using (var replay = await managerClient.PostAsJsonAsync("/api/staff", create))
        {
            Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
            Assert.Equal(id, (await replay.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
        }

        var second = await JsonAsync(managerClient.PostAsJsonAsync("/api/staff", new
        {
            requestId = Guid.NewGuid(),
            fullName = "Alex Studio"
        }), HttpStatusCode.Created);
        Assert.Equal("#db2777", second.GetProperty("avatarColor").GetString());
        Assert.Equal(JsonValueKind.Null, second.GetProperty("title").ValueKind);

        var page = await JsonAsync(managerClient.GetAsync("/api/staff?search=alex&page=1&pageSize=1"));
        Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(2, page.GetProperty("pagination").GetProperty("totalCount").GetInt32());
        await CheckAsync(managerClient.GetAsync("/api/staff?search=x&pageSize=49"), HttpStatusCode.BadRequest);
        await CheckAsync(managerClient.GetAsync("/api/staff?search=%00"), HttpStatusCode.BadRequest);
        var titleSearch = await JsonAsync(managerClient.GetAsync("/api/staff?search=%25"));
        Assert.Equal(id, Assert.Single(titleSearch.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());

        var entry = await JsonAsync(cashierClient.GetAsync($"/api/staff/picker/{id}"));
        Assert.Equal(new[] { "avatarColor", "fullName", "id", "title" },
            entry.EnumerateObject().Select(field => field.Name).Order().ToArray());
        var choices = await JsonAsync(cashierClient.GetAsync("/api/staff/picker?search=service"));
        Assert.Equal(id, Assert.Single(choices.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        await CheckAsync(cashierClient.GetAsync($"/api/staff/{id}"), HttpStatusCode.Forbidden);

        using var other = Client(app, otherTenant, cookies: false);
        other.DefaultRequestHeaders.Authorization = new("Bearer", managerToken);
        await CheckAsync(other.GetAsync($"/api/staff/{id}"), HttpStatusCode.NotFound);
        await CheckAsync(other.GetAsync($"/api/staff/picker/{id}"), HttpStatusCode.NotFound);
        await CheckAsync(other.DeleteAsync($"/api/staff/{id}?expectedVersion=1"), HttpStatusCode.NotFound);

        var update = new { expectedVersion = 1, fullName = "Alex Studio", title = "Senior staff" };
        var changed = await JsonAsync(managerClient.PutAsJsonAsync($"/api/staff/{id}", update));
        Assert.Equal(2, changed.GetProperty("version").GetInt64());
        await CheckAsync(managerClient.PutAsJsonAsync($"/api/staff/{id}", update), HttpStatusCode.Conflict);
        await CheckAsync(managerClient.DeleteAsync($"/api/staff/{id}?expectedVersion=1"), HttpStatusCode.Conflict);
        await CheckAsync(managerClient.DeleteAsync($"/api/staff/{id}?expectedVersion=2"), HttpStatusCode.NoContent);
        await CheckAsync(managerClient.GetAsync($"/api/staff/{id}"), HttpStatusCode.NotFound);
        await CheckAsync(cashierClient.GetAsync($"/api/staff/picker/{id}"), HttpStatusCode.NotFound);
        await CheckAsync(managerClient.PostAsJsonAsync("/api/staff", create), HttpStatusCode.Conflict);

        var archived = await staff.StaffProfiles.AsNoTracking()
            .SingleAsync(profile => profile.TenantId == firstTenant && profile.Id == id);
        Assert.False(archived.IsActive);
        Assert.Equal(3, archived.Version);
        var audit = await services.GetRequiredService<AuditDbContext>().AuditEvents.AsNoTracking()
            .Where(item => item.TenantId == firstTenant && item.Action.StartsWith("staff."))
            .ToListAsync();
        Assert.Equal(4, audit.Count);
        Assert.Equal(2, audit.Count(item => item.Action == AuditActions.StaffCreated));
        Assert.Single(audit, item => item.Action == AuditActions.StaffUpdated);
        Assert.Single(audit, item => item.Action == AuditActions.StaffArchived);
        Assert.All(audit, item =>
        {
            Assert.Equal(manager.Id, item.ActorUserId);
            Assert.Null(item.TargetUserId);
            Assert.Null(item.Reason);
            Assert.NotEmpty(item.CorrelationId);
        });
    }

    [Fact]
    public async Task Staff_write_rechecks_membership_after_an_in_flight_demotion()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("tasks");
        await using var app = new StaffWebApplicationFactory(connectionString);
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<OpenIddictSeeder>().SeedAsync(CancellationToken.None);
        var tenant = await AddTenantAsync(services);
        var manager = await AddUserAsync(services, tenant, MembershipRole.Admin);
        using var client = Client(app, tenant, cookies: true);
        client.DefaultRequestHeaders.Authorization = new("Bearer", await LoginAsync(client, manager));
        await CheckAsync(client.GetAsync("/api/staff"), HttpStatusCode.OK);

        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var cancellationToken = deadline.Token;
        await using var blocker = new NpgsqlConnection(connectionString);
        await blocker.OpenAsync(cancellationToken);
        await using var demotion = await blocker.BeginTransactionAsync(cancellationToken);
        await using var change = new NpgsqlCommand("""
            UPDATE tenant_memberships
            SET "Role" = @role, "Version" = "Version" + 1, "UpdatedAtUtc" = now()
            WHERE "TenantId" = @tenant AND "UserId" = @user
            """, blocker, demotion);
        change.Parameters.AddWithValue("role", MembershipRole.Member.ToString());
        change.Parameters.AddWithValue("tenant", tenant);
        change.Parameters.AddWithValue("user", manager.Id);
        Assert.Equal(1, await change.ExecuteNonQueryAsync(cancellationToken));

        var id = Guid.NewGuid();
        var pending = client.PostAsJsonAsync("/api/staff", new { requestId = id, fullName = "Uncommitted staff" },
            cancellationToken);
        await WaitForMembershipRecheckAsync(connectionString, blocker.ProcessID, pending, cancellationToken);
        await demotion.CommitAsync(cancellationToken);
        await CheckAsync(pending, HttpStatusCode.Forbidden);

        Assert.False(await services.GetRequiredService<StaffDbContext>().StaffProfiles.AsNoTracking()
            .AnyAsync(profile => profile.TenantId == tenant && profile.Id == id, cancellationToken));
        Assert.False(await services.GetRequiredService<AuditDbContext>().AuditEvents.AsNoTracking()
            .AnyAsync(item => item.TenantId == tenant && item.Action == AuditActions.StaffCreated, cancellationToken));
    }

    [Fact]
    public async Task Demo_seed_keeps_existing_staff_edits_and_archive()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var db = new StaffDbContext(new DbContextOptionsBuilder<StaffDbContext>()
            .UseNpgsql(connection).Options);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var catalog = new StaffDemoManifestCatalog();
        var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
        var item = catalog.Load()[0];
        var staff = await db.StaffProfiles.SingleAsync(row => row.TenantId == item.TenantId && row.Id == item.Id);
        Assert.Equal(item.FullName, staff.FullName);

        staff.IsActive = false;
        staff.Title = "Edited fixture";
        staff.Version++;
        await db.SaveChangesAsync();

        var seeder = new StaffDemoManifestSeeder(db, catalog, new StaffDemoManifestValidator(catalog), new EnabledDemo());
        await seeder.PreflightAsync(manifest, CancellationToken.None);
        await seeder.ApplyAsync(manifest, CancellationToken.None);

        db.ChangeTracker.Clear();
        var stored = await db.StaffProfiles.SingleAsync(row => row.TenantId == item.TenantId && row.Id == item.Id);
        Assert.False(stored.IsActive);
        Assert.Equal("Edited fixture", stored.Title);
        Assert.Equal(2, stored.Version);
        await transaction.RollbackAsync();
    }

    private static async Task<Guid> AddTenantAsync(IServiceProvider services)
    {
        var tenants = services.GetRequiredService<TenantsDbContext>();
        var tenantId = Guid.NewGuid();
        tenants.Tenants.Add(new TenantEntity
        {
            Id = tenantId,
            Name = "Fictional staff shop",
            Slug = $"staff-{tenantId:N}",
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });
        await tenants.SaveChangesAsync();
        return tenantId;
    }

    private static async Task<LoginIdentity> AddUserAsync(
        IServiceProvider services, Guid tenantId, MembershipRole role)
    {
        var users = services.GetRequiredService<UserManager<AuthUserEntity>>();
        var id = Guid.NewGuid().ToString("N");
        var email = $"staff-{id}@example.test";
        var password = $"Integration!Q1{Guid.NewGuid():N}";
        var created = await users.CreateAsync(new AuthUserEntity
        {
            Id = id,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Status = AuthAccountStatus.Active,
            DisplayName = "Fictional staff tester"
        }, password);
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Code)));
        await AddMembershipAsync(services, tenantId, id, role);
        return new(id, email, password);
    }

    private static async Task AddMembershipAsync(IServiceProvider services, Guid tenantId, string userId, MembershipRole role)
    {
        var memberships = services.GetRequiredService<MembershipsDbContext>();
        memberships.Memberships.Add(new MembershipEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            Role = role.ToString(),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });
        await memberships.SaveChangesAsync();
    }

    private static HttpClient Client(StaffWebApplicationFactory app, Guid tenantId, bool cookies)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = cookies
        });
        client.DefaultRequestHeaders.Add(HeaderNames.TenantId, tenantId.ToString("D"));
        return client;
    }

    private static async Task<string> LoginAsync(HttpClient client, LoginIdentity login)
    {
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
        var authorize = QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = "saas-web",
            ["redirect_uri"] = RedirectUri,
            ["response_type"] = "code",
            ["scope"] = "openid profile email tenant",
            ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
            ["code_challenge_method"] = "S256",
            ["state"] = Guid.NewGuid().ToString("N"),
            ["nonce"] = Guid.NewGuid().ToString("N")
        });
        using var challenge = await client.GetAsync(authorize);
        Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
        Assert.Equal("/Account/Login", challenge.Headers.Location?.AbsolutePath);
        var html = await client.GetStringAsync(challenge.Headers.Location);
        using var signedIn = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = HiddenField(html, "__RequestVerificationToken"),
            ["ReturnUrl"] = HiddenField(html, "ReturnUrl"),
            ["Input.Email"] = login.Email,
            ["Input.Password"] = login.Password
        }));
        Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
        using var authorization = await client.GetAsync(signedIn.Headers.Location);
        Assert.Equal(HttpStatusCode.Redirect, authorization.StatusCode);
        var code = Assert.Single(QueryHelpers.ParseQuery(authorization.Headers.Location!.Query)["code"]);
        var token = await JsonAsync(client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = "saas-web",
            ["redirect_uri"] = RedirectUri,
            ["code"] = Assert.IsType<string>(code),
            ["code_verifier"] = verifier
        })));
        return Assert.IsType<string>(token.GetProperty("access_token").GetString());
    }

    private static string HiddenField(string html, string name)
    {
        var match = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*value=\"([^\"]*)\"[^>]*>",
            RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        Assert.True(match.Success, $"Missing {name} on the sign-in form.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static async Task WaitForMembershipRecheckAsync(string connectionString, int blockerPid,
        Task<HttpResponseMessage> pending, CancellationToken cancellationToken)
    {
        await using var observer = new NpgsqlConnection(connectionString);
        await observer.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            SELECT EXISTS (
                SELECT 1 FROM pg_stat_activity
                WHERE datname = current_database() AND wait_event_type = 'Lock'
                    AND query LIKE '%FROM tenant_memberships%FOR SHARE%'
                    AND @blocker = ANY(pg_blocking_pids(pid)))
            """, observer);
        command.Parameters.AddWithValue("blocker", blockerPid);
        while (await command.ExecuteScalarAsync(cancellationToken) is not true)
        {
            Assert.False(pending.IsCompleted, "The Staff write finished before locking the manager membership.");
            await Task.Delay(25, cancellationToken);
        }
    }

    private static async Task CheckAsync(Task<HttpResponseMessage> operation, HttpStatusCode expected)
    {
        using var response = await operation;
        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task<JsonElement> JsonAsync(Task<HttpResponseMessage> operation, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await operation;
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private sealed record LoginIdentity(string Id, string Email, string Password);

    private sealed class EnabledDemo : IOptionsMonitor<DemoModeOptions>
    {
        public DemoModeOptions CurrentValue { get; } = new() { Enabled = true };
        public DemoModeOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<DemoModeOptions, string?> listener) => null;
    }

    private sealed class StaffWebApplicationFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            if (new[] { "POSTGRES_DB", "POSTGRES_USER", "POSTGRES_PASSWORD" }
                .Any(name => Environment.GetEnvironmentVariable(name) is not null))
                throw new InvalidOperationException("Run Staff integration through the disposable PostgreSQL fixture.");

            builder.UseEnvironment(Environments.Development).ConfigureHostConfiguration(configuration =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = connectionString,
                    ["Application:ApplyMigrationsOnStartup"] = "false",
                    ["Application:SeedReferenceData"] = "false",
                    [DemoModeOptions.EnabledKey] = "false",
                    [DemoModeOptions.PasswordKey] = "",
                    ["Authentication:Issuer"] = "https://localhost/",
                    ["Authentication:WebClientRedirectUris:0"] = RedirectUri,
                    ["Tenancy:HeaderName"] = HeaderNames.TenantId,
                    ["Deployment:DataProtectionKeysPath"] = "",
                    ["Email:Provider"] = "Disabled",
                    ["POSTHOG_PROJECT_TOKEN"] = "",
                    ["POSTHOG_HOST"] = ""
                }));
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.ConfigureServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider());
    }
}
