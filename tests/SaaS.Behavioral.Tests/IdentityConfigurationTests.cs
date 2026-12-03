using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using OpenIddict.EntityFrameworkCore.Models;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Auth.Services;
using SaaS.Shared.Configuration.DemoData;
using SaaS.Shared.Extensions;
using System.Security.Claims;
using SaaS.Testing;

namespace SaaS.Behavioral.Tests;

public sealed class IdentityConfigurationTests
{
    [Fact]
    public void Model_requires_a_unique_normalized_email_and_keeps_protocol_tables_distinct()
    {
        using var provider = CreateServiceProvider();
        var context = provider.GetRequiredService<AuthDbContext>();
        var userType = context.Model.FindEntityType(typeof(AuthUserEntity))!;
        var email = userType.FindProperty(nameof(AuthUserEntity.NormalizedEmail))!;
        var emailIndex = userType.GetIndexes().Single(index =>
            index.Properties.SequenceEqual([email]));

        Assert.False(email.IsNullable);
        Assert.True(emailIndex.IsUnique);
        Assert.Equal("AspNetUsers", userType.GetTableName());
        Assert.Equal("OpenIddictApplications",
            context.Model.FindEntityType(typeof(OpenIddictEntityFrameworkCoreApplication))!.GetTableName());
    }

    [Fact]
    public async Task Registered_normalizer_and_hasher_handle_email_and_passwords()
    {
        using var provider = CreateServiceProvider();
        var manager = provider.GetRequiredService<UserManager<AuthUserEntity>>();
        var hasher = provider.GetRequiredService<IPasswordHasher<AuthUserEntity>>();
        var user = CreateUser();

        Assert.Equal("PERSON@EXAMPLE.COM", manager.NormalizeEmail("Person@example.com"));

        var hash = hasher.HashPassword(user, "Correct-Horse-9!");
        Assert.NotEqual("Correct-Horse-9!", hash);
        Assert.NotEqual(PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, hash, "Correct-Horse-9!"));
        Assert.Equal(PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, hash, "wrong-password"));
    }

    [Fact]
    public async Task Sign_in_and_cookie_rules_reject_disabled_and_locked_users()
    {
        using var provider = CreateServiceProvider();
        var manager = provider.GetRequiredService<AuthSignInManager>();
        var profileCatalog = provider.GetRequiredService<IPublishedDemoProfileCatalog>();
        var disabled = CreateUser().WithStatus(AuthAccountStatus.Disabled);

        Assert.False(await manager.CanSignInAsync(disabled));
        Assert.False(AuthCookieEvents.UserCanRetainCookie(
            disabled.ToModel(), DateTimeOffset.UtcNow, demoModeEnabled: false, profileCatalog));

        var locked = CreateUser();
        locked.LockoutEnabled = true;
        locked.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(5);
        Assert.Equal(SignInResult.LockedOut,
            await manager.CheckPasswordSignInAsync(locked, "unused", lockoutOnFailure: true));
        Assert.False(AuthCookieEvents.UserCanRetainCookie(
            locked.ToModel(), DateTimeOffset.UtcNow, demoModeEnabled: false, profileCatalog));
    }

    [Fact]
    public void Di_options_and_claims_match_the_identity_security_contract()
    {
        using var provider = CreateServiceProvider();
        Assert.NotNull(provider.GetRequiredService<IUserStore<AuthUserEntity>>());
        Assert.NotNull(provider.GetRequiredService<IRoleStore<AuthRoleEntity>>());
        Assert.NotNull(provider.GetRequiredService<RoleManager<AuthRoleEntity>>());
        Assert.NotNull(provider.GetRequiredService<AuthSignInManager>());
        Assert.NotNull(provider.GetRequiredService<IUserClaimsPrincipalFactory<AuthUserEntity>>());

        var identity = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;
        Assert.True(identity.User.RequireUniqueEmail);
        Assert.Equal(12, identity.Password.RequiredLength);
        Assert.Equal(5, identity.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), identity.Lockout.DefaultLockoutTimeSpan);
        Assert.True(identity.SignIn.RequireConfirmedEmail);
        Assert.Contains(TokenOptions.DefaultProvider, identity.Tokens.ProviderMap.Keys);

        var hasher = provider.GetRequiredService<IOptions<PasswordHasherOptions>>().Value;
        Assert.Equal(PasswordHasherCompatibilityMode.IdentityV3, hasher.CompatibilityMode);
        Assert.Equal(100_000, hasher.IterationCount);

        var cookie = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        Assert.Equal("__Host-saas-auth", cookie.Cookie.Name);
        Assert.True(cookie.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, cookie.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Lax, cookie.Cookie.SameSite);
        Assert.Equal(TimeSpan.FromHours(8), cookie.ExpireTimeSpan);
        Assert.True(cookie.SlidingExpiration);
        Assert.Equal(typeof(AuthCookieEvents), cookie.EventsType);

        var claims = new ClaimsIdentity("identity", "name", "role");
        claims.AddClaim(new Claim("sub", "stale-user"));
        claims.AddClaim(new Claim("name", "person@example.com"));
        claims.AddClaim(new Claim("email", "stale@example.com"));
        claims.AddClaim(new Claim("role", "User"));
        var result = new AuthClaimsService().Enrich(
            CreateUser().ToModel(),
            new ClaimsPrincipal(claims),
            DateTimeOffset.UtcNow);
        Assert.True(result.IsSuccess);
        Assert.Equal("user-1", result.Value.FindFirst("sub")?.Value);
        Assert.Equal("Person", result.Value.FindFirst("name")?.Value);
        Assert.Equal("person@example.com", result.Value.FindFirst("email")?.Value);
        Assert.Single(result.Value.FindAll("name"));
        Assert.DoesNotContain(result.Value.Claims, claim => claim.Type.Contains("tenant", StringComparison.OrdinalIgnoreCase));
    }

    private static ServiceProvider CreateServiceProvider()
    {
        using var credentials = TestOpenIddictCredentials.Create();
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                "Host=localhost;Database=saas_test;Username=postgres;Password=postgres",
            ["Authentication:Issuer"] = "http://127.0.0.1:5078/"
        };
        credentials.Apply(values);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var environment = new TestWebHostEnvironment();
        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<IWebHostEnvironment>(environment)
            .AddSaaSApplication()
            .AddSaaSPersistence(configuration, environment)
            .BuildServiceProvider();
    }

    private static AuthUserEntity CreateUser() => new()
    {
        Id = "user-1",
        UserName = "person@example.com",
        NormalizedUserName = "PERSON@EXAMPLE.COM",
        Email = "person@example.com",
        NormalizedEmail = "PERSON@EXAMPLE.COM",
        EmailConfirmed = true,
        DisplayName = "Person",
        Status = AuthAccountStatus.Active
    };

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = typeof(Program).Assembly.GetName().Name!;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = AppContext.BaseDirectory;
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

file static class AuthUserTestExtensions
{
    public static AuthUserEntity WithStatus(this AuthUserEntity user, AuthAccountStatus status)
    {
        user.Status = status;
        return user;
    }
}
