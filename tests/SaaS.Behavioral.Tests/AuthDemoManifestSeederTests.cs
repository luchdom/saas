using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.DemoData;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Behavioral.Tests;

public sealed class AuthDemoManifestSeederTests
{
    private const string Password = "Published-Demo-9!";

    [Fact]
    public async Task Seed_creates_and_repeats_only_manifest_owned_users_roles_and_assignments()
    {
        await using var harness = await AuthSeederHarness.CreateAsync();
        var manifest = Manifest(
            Role("role-user", "User"),
            Profile("user-1", "user@demo.local", "Demo User", "User"));

        await harness.SeedAsync(manifest);
        await harness.SeedAsync(manifest);

        var user = Assert.Single(harness.Context.Users);
        Assert.Equal("user-1", user.Id);
        Assert.Equal("USER@DEMO.LOCAL", user.NormalizedEmail);
        Assert.Equal(AuthAccountStatus.Active, user.Status);
        Assert.True(user.EmailConfirmed);
        Assert.True(user.LockoutEnabled);
        Assert.Equal(0, user.AccessFailedCount);
        Assert.Equal(["User"], await harness.UserManager.GetRolesAsync(user));
        Assert.Equal("role-user", Assert.Single(harness.Context.Roles).Id);
    }

    [Fact]
    public async Task Seed_reconciles_owned_fields_and_rotates_security_stamp_only_when_password_changes()
    {
        await using var harness = await AuthSeederHarness.CreateAsync();
        var initial = Manifest(Role("role-user", "User"), Profile("user-1", "user@demo.local", "Demo User", "User"));
        await harness.SeedAsync(initial);
        var original = Assert.Single(harness.Context.Users);
        var originalSecurityStamp = original.SecurityStamp;
        var originalPasswordHash = original.PasswordHash;

        harness.Context.Entry(original).State = EntityState.Detached;
        harness.Options.SetPassword("Replacement-Demo-8!");
        var changed = Manifest(Role("role-user", "User"),
            Profile("user-1", "user@demo.local", "Updated User", "User", "Disabled"));
        await harness.SeedAsync(changed);

        var updated = Assert.Single(harness.Context.Users);
        Assert.Equal("Updated User", updated.DisplayName);
        Assert.Equal(AuthAccountStatus.Disabled, updated.Status);
        Assert.NotEqual(originalPasswordHash, updated.PasswordHash);
        Assert.NotEqual(originalSecurityStamp, updated.SecurityStamp);
    }

    [Fact]
    public async Task Seed_rejects_later_normalized_key_conflict_before_any_writes()
    {
        await using var harness = await AuthSeederHarness.CreateAsync();
        var unrelated = new AuthUserEntity
        {
            Id = "unrelated",
            UserName = "taken@demo.local",
            Email = "taken@demo.local",
            DisplayName = "Unrelated",
            EmailConfirmed = true,
            Status = AuthAccountStatus.Active
        };
        Assert.True((await harness.UserManager.CreateAsync(unrelated, Password)).Succeeded);

        var manifest = Manifest(
            Role("role-user", "User"),
            Profile("first", "first@demo.local", "First", "User"),
            Profile("second", "taken@demo.local", "Second", "User"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.SeedAsync(manifest));
        Assert.DoesNotContain(harness.Context.Users, user => user.Id == "first" || user.Id == "second");
        Assert.Empty(harness.Context.Roles);
        Assert.Single(harness.Context.Users);
    }

    [Fact]
    public async Task Seed_fails_closed_on_unexpected_role_without_removing_it_or_updating_the_user()
    {
        await using var harness = await AuthSeederHarness.CreateAsync();
        var initial = Manifest(Role("role-user", "User"), Profile("user-1", "user@demo.local", "Original", "User"));
        await harness.SeedAsync(initial);
        var user = Assert.Single(harness.Context.Users);
        Assert.True((await harness.RoleManager.CreateAsync(new AuthRoleEntity { Id = "role-extra", Name = "Extra" })).Succeeded);
        Assert.True((await harness.UserManager.AddToRoleAsync(user, "Extra")).Succeeded);

        var changed = Manifest(Role("role-user", "User"), Profile("user-1", "user@demo.local", "Changed", "User"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.SeedAsync(changed));

        var unchanged = Assert.Single(harness.Context.Users);
        Assert.Equal("Original", unchanged.DisplayName);
        Assert.Contains("Extra", await harness.UserManager.GetRolesAsync(unchanged));
    }

    private static PublishedDemoManifest Manifest(
        PublishedDemoPlatformRole role,
        params PublishedDemoProfile[] profiles) =>
        new([role], profiles, [], [], []);

    private static PublishedDemoPlatformRole Role(string id, string name) => new(id, name);

    private static PublishedDemoProfile Profile(
        string id,
        string email,
        string displayName,
        string role,
        string status = "Active") =>
        new(id, email, displayName, role, status, false, null);

    private sealed class AuthSeederHarness : IAsyncDisposable
    {
        private readonly ServiceProvider provider;

        private AuthSeederHarness(ServiceProvider provider, MutableDemoModeOptions options)
        {
            this.provider = provider;
            Options = options;
            Context = provider.GetRequiredService<AuthDbContext>();
            UserManager = provider.GetRequiredService<UserManager<AuthUserEntity>>();
            RoleManager = provider.GetRequiredService<RoleManager<AuthRoleEntity>>();
        }

        public AuthDbContext Context { get; }
        public UserManager<AuthUserEntity> UserManager { get; }
        public RoleManager<AuthRoleEntity> RoleManager { get; }
        public MutableDemoModeOptions Options { get; }

        public static async Task<AuthSeederHarness> CreateAsync()
        {
            var options = new MutableDemoModeOptions(Password);
            var provider = new ServiceCollection()
                .AddLogging()
                .AddDbContext<AuthDbContext>(builder => builder.UseInMemoryDatabase($"auth-demo-{Guid.NewGuid():N}"))
                .AddIdentityCore<AuthUserEntity>()
                .AddRoles<AuthRoleEntity>()
                .AddEntityFrameworkStores<AuthDbContext>()
                .Services
                .AddSingleton<IOptionsMonitor<DemoModeOptions>>(options)
                .BuildServiceProvider();
            var harness = new AuthSeederHarness(provider, options);
            await harness.Context.Database.EnsureCreatedAsync();
            return harness;
        }

        public Task SeedAsync(PublishedDemoManifest manifest) =>
            new AuthDemoManifestSeeder(Context, UserManager, RoleManager, Options)
                .SeedAsync(manifest, CancellationToken.None);

        public ValueTask DisposeAsync() => provider.DisposeAsync();
    }

    private sealed class MutableDemoModeOptions(string password) : IOptionsMonitor<DemoModeOptions>
    {
        private DemoModeOptions value = new() { Enabled = true, Password = password };

        public DemoModeOptions CurrentValue => value;
        public DemoModeOptions Get(string? name) => value;
        public IDisposable OnChange(Action<DemoModeOptions, string?> listener) => NoopDisposable.Instance;
        public void SetPassword(string password) => value = new DemoModeOptions { Enabled = true, Password = password };

        private sealed class NoopDisposable : IDisposable
        {
            public static NoopDisposable Instance { get; } = new();
            public void Dispose() { }
        }
    }
}
