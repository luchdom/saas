using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.DemoData;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Billing.Data;
using SaaS.Modules.Billing.Data.DemoData;
using SaaS.Modules.Billing.Data.Entities;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.DemoData;
using SaaS.Modules.Tasks.Data;
using SaaS.Modules.Tasks.Data.DemoData;
using SaaS.Modules.Tasks.Data.Entities;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.DemoData;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Behavioral.Tests;

public sealed class PublishedDemoSeedOrchestratorTests
{
    [Theory]
    [InlineData("tenant")]
    [InlineData("billing")]
    [InlineData("tasks")]
    public async Task Later_Module_Ownership_Conflict_Prevents_All_Manifest_Writes(string conflictingModule)
    {
        await using var harness = await OrchestratorHarness.CreateAsync();
        await harness.AddOwnershipConflictAsync(conflictingModule);
        var before = await harness.CountRowsAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.Orchestrator.SeedAsync(CancellationToken.None));

        Assert.Equal(before, await harness.CountRowsAsync());
    }

    private sealed class OrchestratorHarness : IAsyncDisposable
    {
        private readonly ServiceProvider provider;
        private readonly IServiceScope scope;
        private readonly PublishedDemoManifest manifest;

        private OrchestratorHarness(ServiceProvider provider, IServiceScope scope, PublishedDemoManifest manifest)
        {
            this.provider = provider;
            this.scope = scope;
            this.manifest = manifest;
            Auth = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
            Tenants = scope.ServiceProvider.GetRequiredService<TenantsDbContext>();
            Memberships = scope.ServiceProvider.GetRequiredService<MembershipsDbContext>();
            Billing = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            Tasks = scope.ServiceProvider.GetRequiredService<TasksDbContext>();
            Orchestrator = scope.ServiceProvider.GetRequiredService<IPublishedDemoSeedOrchestrator>();
            TasksCatalog = scope.ServiceProvider.GetRequiredService<ITasksDemoManifestCatalog>();
        }

        public AuthDbContext Auth { get; }
        public TenantsDbContext Tenants { get; }
        public MembershipsDbContext Memberships { get; }
        public BillingDbContext Billing { get; }
        public TasksDbContext Tasks { get; }
        public ITasksDemoManifestCatalog TasksCatalog { get; }
        public IPublishedDemoSeedOrchestrator Orchestrator { get; }

        public static async Task<OrchestratorHarness> CreateAsync()
        {
            var manifest = new EmbeddedPublishedDemoManifestLoader().Load();
            var services = new ServiceCollection()
                .AddLogging()
                .AddDbContext<AuthDbContext>(options => options.UseInMemoryDatabase($"auth-orchestrator-{Guid.NewGuid():N}"))
                .AddDbContext<TenantsDbContext>(options => options.UseInMemoryDatabase($"tenants-orchestrator-{Guid.NewGuid():N}"))
                .AddDbContext<MembershipsDbContext>(options => options.UseInMemoryDatabase($"memberships-orchestrator-{Guid.NewGuid():N}"))
                .AddDbContext<BillingDbContext>(options => options.UseInMemoryDatabase($"billing-orchestrator-{Guid.NewGuid():N}"))
                .AddDbContext<TasksDbContext>(options => options.UseInMemoryDatabase($"tasks-orchestrator-{Guid.NewGuid():N}"))
                .AddIdentityCore<AuthUserEntity>()
                .AddRoles<AuthRoleEntity>()
                .AddEntityFrameworkStores<AuthDbContext>()
                .Services;
            services.AddSingleton<IOptionsMonitor<DemoModeOptions>>(new EnabledDemoOptions());
            services.AddSingleton<IPublishedDemoManifestLoader>(new FixedManifestLoader(manifest));
            services.AddSingleton<ITasksDemoManifestCatalog, TasksDemoManifestCatalog>();
            services.AddSingleton<TasksDemoManifestValidator>();
            services.AddSingleton<IPublishedDemoManifestValidator>(provider =>
                provider.GetRequiredService<TasksDemoManifestValidator>());
            services.AddScoped<IPublishedDemoSeedOrchestrator, PublishedDemoSeedOrchestrator>();
            services.AddScoped<IPublishedDemoManifestSeeder, AuthDemoManifestSeeder>();
            services.AddScoped<IPublishedDemoManifestSeeder, TenantsDemoManifestSeeder>();
            services.AddScoped<IPublishedDemoManifestSeeder, MembershipsDemoManifestSeeder>();
            services.AddScoped<IPublishedDemoManifestSeeder, BillingDemoManifestSeeder>();
            services.AddScoped<IPublishedDemoManifestSeeder, TasksDemoManifestSeeder>();

            var provider = services.BuildServiceProvider();
            var scope = provider.CreateScope();
            var harness = new OrchestratorHarness(provider, scope, manifest);
            await harness.Auth.Database.EnsureCreatedAsync();
            await harness.Tenants.Database.EnsureCreatedAsync();
            await harness.Memberships.Database.EnsureCreatedAsync();
            await harness.Billing.Database.EnsureCreatedAsync();
            await harness.Tasks.Database.EnsureCreatedAsync();
            return harness;
        }

        public async Task AddOwnershipConflictAsync(string conflictingModule)
        {
            switch (conflictingModule)
            {
                case "tenant":
                    var tenant = manifest.Tenants[0];
                    Tenants.Tenants.Add(new TenantEntity
                    {
                        Id = tenant.Id,
                        Name = tenant.Name,
                        Slug = "conflicting-tenant",
                        Status = tenant.Status,
                        CreatedAtUtc = tenant.CreatedAtUtc,
                        UpdatedAtUtc = tenant.UpdatedAtUtc
                    });
                    await Tenants.SaveChangesAsync();
                    break;
                case "billing":
                    var subscription = manifest.Subscriptions[0];
                    Billing.TenantSubscriptions.Add(new TenantSubscriptionEntity
                    {
                        Id = Guid.NewGuid(),
                        TenantId = subscription.TenantId,
                        Provider = subscription.Provider,
                        PlanCode = "conflict",
                        Status = "Active",
                        CurrentPeriodStartUtc = subscription.CurrentPeriodStartUtc,
                        CurrentPeriodEndUtc = subscription.CurrentPeriodEndUtc,
                        CreatedAtUtc = subscription.CreatedAtUtc,
                        UpdatedAtUtc = subscription.UpdatedAtUtc
                    });
                    await Billing.SaveChangesAsync();
                    break;
                case "tasks":
                    var task = TasksCatalog.Load().Tasks[0];
                    Tasks.TaskItems.Add(new TaskItemEntity
                    {
                        Id = task.Id,
                        TenantId = Guid.NewGuid(),
                        Title = task.Title,
                        Description = task.Description,
                        Status = task.Status,
                        CreatedAtUtc = task.CreatedAtUtc,
                        UpdatedAtUtc = task.UpdatedAtUtc
                    });
                    await Tasks.SaveChangesAsync();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(conflictingModule));
            }
        }

        public async Task<RowCounts> CountRowsAsync() => new(
            await Auth.Users.CountAsync(),
            await Auth.Roles.CountAsync(),
            await Tenants.Tenants.CountAsync(),
            await Memberships.Memberships.CountAsync(),
            await Billing.TenantSubscriptions.CountAsync(),
            await Tasks.TaskItems.CountAsync());

        public async ValueTask DisposeAsync()
        {
            scope.Dispose();
            await provider.DisposeAsync();
        }
    }

    private sealed class FixedManifestLoader(PublishedDemoManifest manifest) : IPublishedDemoManifestLoader
    {
        public PublishedDemoManifest Load() => manifest;
    }

    private sealed record RowCounts(
        int Users,
        int Roles,
        int Tenants,
        int Memberships,
        int Subscriptions,
        int Tasks);

    private sealed class EnabledDemoOptions : IOptionsMonitor<DemoModeOptions>
    {
        private static readonly DemoModeOptions Value = new() { Enabled = true, Password = "Published-Demo-9!" };

        public DemoModeOptions CurrentValue => Value;
        public DemoModeOptions Get(string? name) => Value;
        public IDisposable OnChange(Action<DemoModeOptions, string?> listener) => NoopDisposable.Instance;

        private sealed class NoopDisposable : IDisposable
        {
            public static NoopDisposable Instance { get; } = new();
            public void Dispose() { }
        }
    }
}
