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
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Audit.Data.Repositories;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Catalog;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Catalog.Data.Entities;
using SaaS.Modules.Customers;
using SaaS.Modules.Customers.Data.Repositories;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Constants;
using SaaS.Shared.Persistence;

namespace SaaS.Integration.Tests;

internal sealed class OrdersPostgresFixture(string connectionString, PlatformAccessContext? assisted = null)
    : WebApplicationFactory<Program>
{
    private const string RedirectUri = "http://127.0.0.1:3000/auth/callback";
    private int failNextAuditWrite;
    private int failNextCustomerLookup;

    public void InterruptNextAuditWrite() => Interlocked.Exchange(ref failNextAuditWrite, 1);
    public void InterruptNextCustomerLookup() => Interlocked.Exchange(ref failNextCustomerLookup, 1);

    internal async Task<Shop> CreateShopAsync(bool includesTax = false, bool hasRegister = true)
    {
        await using var scope = Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var owner = await CreateIdentityAsync(services);
        var tenantId = Guid.NewGuid();
        var registerId = Guid.NewGuid();
        var tenantDb = services.GetRequiredService<TenantsDbContext>();
        tenantDb.Tenants.Add(new TenantEntity
        {
            Id = tenantId, Name = "Fictional Orders shop", Slug = $"orders-test-{tenantId:N}",
            Status = TenantStatus.Active.ToString(), CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        });
        if (hasRegister)
        {
            tenantDb.PosShops.Add(new PosShopEntity
            {
                TenantId = tenantId, RegisterId = registerId, RegisterName = "Register 1",
                LocationId = Guid.NewGuid(), LocationName = "São Paulo",
                PricesIncludeTax = includesTax, InitialOwnerUserId = owner.Id
            });
        }

        await tenantDb.SaveChangesAsync();
        await AddMembershipAsync(services, tenantId, owner.Id, MembershipRole.Owner);
        return new(tenantId, registerId, owner);
    }

    internal async Task<Operator> AddCashierAsync(Guid tenantId)
    {
        await using var scope = Services.CreateAsyncScope();
        var cashier = await CreateIdentityAsync(scope.ServiceProvider);
        await AddMembershipAsync(scope.ServiceProvider, tenantId, cashier.Id, MembershipRole.Member);
        return cashier;
    }

    internal async Task DeactivateMembershipAsync(Guid tenantId, string userId)
    {
        await using var scope = Services.CreateAsyncScope();
        var memberships = scope.ServiceProvider.GetRequiredService<MembershipsDbContext>();
        Assert.Equal(1, await memberships.Memberships.Where(member => member.TenantId == tenantId && member.UserId == userId)
            .ExecuteUpdateAsync(update => update.SetProperty(member => member.Status, MembershipStatus.Inactive.ToString())));
    }

    internal async Task<Guid> AddRateAsync(Shop shop, string name, decimal amount)
    {
        await using var scope = Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var rate = new CatalogTaxRateEntity
        {
            TenantId = shop.TenantId, Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToUpperInvariant(), Rate = amount
        };
        catalog.TaxRates.Add(rate);
        await catalog.SaveChangesAsync();
        return rate.Id;
    }

    internal async Task<Guid> AddCatalogItemAsync(
        Shop shop, string name, decimal price, Guid? rateId, CatalogItemType type = CatalogItemType.Product)
    {
        await using var scope = Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var item = new CatalogItemEntity
        {
            TenantId = shop.TenantId, Id = Guid.NewGuid(), Name = name, Type = type.ToString(), DisplayAmount = price,
            TaxRateId = rateId, IsAvailable = true, SearchName = name.ToLowerInvariant(), SearchText = name.ToLowerInvariant(),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        catalog.CatalogItems.Add(item);
        await catalog.SaveChangesAsync();
        return item.Id;
    }

    internal HttpClient Client(Guid tenantId, bool cookies = false)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = cookies
        });
        client.DefaultRequestHeaders.Add(HeaderNames.TenantId, tenantId.ToString("D"));
        return client;
    }

    internal async Task<HttpClient> SignInAsync(Guid tenantId, Operator user)
    {
        var client = Client(tenantId, cookies: true);
        try
        {
            var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
            var authorization = QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?>
            {
                ["client_id"] = "saas-web", ["redirect_uri"] = RedirectUri, ["response_type"] = "code",
                ["scope"] = "openid profile email tenant",
                ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
                ["code_challenge_method"] = "S256", ["state"] = Guid.NewGuid().ToString("N"), ["nonce"] = Guid.NewGuid().ToString("N")
            });
            using var challenge = await client.GetAsync(authorization);
            Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
            Assert.Equal("/Account/Login", challenge.Headers.Location?.AbsolutePath);
            var loginPage = await client.GetStringAsync(challenge.Headers.Location);
            using var signedIn = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = HiddenField(loginPage, "__RequestVerificationToken"),
                ["ReturnUrl"] = HiddenField(loginPage, "ReturnUrl"),
                ["Input.Email"] = user.Email,
                ["Input.Password"] = user.Password
            }));
            Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
            using var authorized = await client.GetAsync(signedIn.Headers.Location);
            Assert.Equal(HttpStatusCode.Redirect, authorized.StatusCode);
            var code = Assert.Single(QueryHelpers.ParseQuery(authorized.Headers.Location!.Query)["code"]);
            using var tokenResponse = await client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code", ["client_id"] = "saas-web", ["redirect_uri"] = RedirectUri,
                ["code"] = Assert.IsType<string>(code), ["code_verifier"] = verifier
            }));
            Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
            var token = (await tokenResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString();
            client.DefaultRequestHeaders.Authorization = new("Bearer", Assert.IsType<string>(token));
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        if (new[] { "POSTGRES_DB", "POSTGRES_USER", "POSTGRES_PASSWORD" }
            .Any(name => Environment.GetEnvironmentVariable(name) is not null))
            throw new InvalidOperationException("Run Orders integration through the disposable PostgreSQL fixture.");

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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.AddScoped<IAuditEventWriter>(provider =>
                new AuditWithFault(provider.GetRequiredService<AuditEventWriter>(), this));
            services.AddScoped<ICustomerPickerReader>(provider =>
                new CustomersWithFault(provider.GetRequiredService<CustomerRepository>(), this));
            if (assisted is not null)
                services.AddSingleton<IPlatformAccessAccessor>(new AssistedActor(assisted));
        });
    }

    private static async Task<Operator> CreateIdentityAsync(IServiceProvider services)
    {
        var id = Guid.NewGuid().ToString("N");
        var email = $"orders-{id}@example.test";
        var password = $"Integration!Q1{Guid.NewGuid():N}";
        var user = new AuthUserEntity
        {
            Id = id, UserName = email, Email = email, EmailConfirmed = true,
            Status = AuthAccountStatus.Active, DisplayName = "Fictional Orders operator"
        };
        var result = await services.GetRequiredService<UserManager<AuthUserEntity>>().CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Code)));
        return new(id, email, password);
    }

    private static async Task AddMembershipAsync(IServiceProvider services, Guid tenantId, string userId, MembershipRole role)
    {
        var memberships = services.GetRequiredService<MembershipsDbContext>();
        memberships.Memberships.Add(new MembershipEntity
        {
            Id = Guid.NewGuid(), TenantId = tenantId, UserId = userId, Role = role.ToString(),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        });
        await memberships.SaveChangesAsync();
    }

    private static string HiddenField(string html, string name)
    {
        var match = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*value=\"([^\"]*)\"[^>]*>",
            RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        Assert.True(match.Success, $"Missing {name} on the sign-in form.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    internal sealed record Operator(string Id, string Email, string Password);
    internal sealed record Shop(Guid TenantId, Guid RegisterId, Operator Owner);
    private sealed record AssistedActor(PlatformAccessContext Current) : IPlatformAccessAccessor;

    private sealed class AuditWithFault(AuditEventWriter inner, OrdersPostgresFixture fixture) : IAuditEventWriter
    {
        public Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken) =>
            inner.WriteAsync(auditEvent, cancellationToken);

        public Task WriteAsync(AuditEvent auditEvent, SharedRelationalTransaction transaction, CancellationToken cancellationToken)
        {
            if (auditEvent.Action.StartsWith("orders.", StringComparison.Ordinal) &&
                Interlocked.Exchange(ref fixture.failNextAuditWrite, 0) == 1)
            {
                throw new AuditWriteException("Simulated unavailable audit store.", new TimeoutException());
            }

            return inner.WriteAsync(auditEvent, transaction, cancellationToken);
        }
    }

    private sealed class CustomersWithFault(CustomerRepository inner, OrdersPostgresFixture fixture) : ICustomerPickerReader
    {
        public Task<IReadOnlyDictionary<Guid, CustomerPickerEntry>> GetPickersAsync(
            Guid tenantId, Guid[] ids, CancellationToken cancellationToken)
        {
            if (Interlocked.Exchange(ref fixture.failNextCustomerLookup, 0) == 1)
                throw new TimeoutException("Simulated unavailable picker store.");

            return inner.GetPickersAsync(tenantId, ids, cancellationToken);
        }
    }
}
