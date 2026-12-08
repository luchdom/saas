using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit.Data;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Billing.Data;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Customers.Data;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Orders.Data;
using SaaS.Modules.Staff.Data;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.ProvisionPosShop;
using SaaS.Modules.Tasks.Data;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Shared.Extensions;

public static class WebApplicationExtensions
{
    private const long DemoSetupLockId = 7_007_000_070;

    public static async Task<bool> TryRunMaintenanceCommandAsync(this WebApplication app, string[] args)
    {
        var migrate = args.Contains("--migrate", StringComparer.OrdinalIgnoreCase);
        var seed = args.Contains("--seed", StringComparer.OrdinalIgnoreCase);

        if (args.Contains(ProvisionPosShopMaintenance.Command, StringComparer.OrdinalIgnoreCase))
        {
            Environment.ExitCode = await ProvisionPosShopMaintenance.RunAsync(app, !migrate && !seed);
            return true;
        }

        if (!migrate && !seed)
        {
            return false;
        }

        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var auditDbContext = services.GetRequiredService<AuditDbContext>();
        var authDbContext = services.GetRequiredService<AuthDbContext>();
        var billingDbContext = services.GetRequiredService<BillingDbContext>();
        var tasksDbContext = services.GetRequiredService<TasksDbContext>();
        var catalogDbContext = services.GetRequiredService<CatalogDbContext>();
        var tenantsDbContext = services.GetRequiredService<TenantsDbContext>();
        var membershipsDbContext = services.GetRequiredService<MembershipsDbContext>();
        var customersDbContext = services.GetRequiredService<CustomersDbContext>();
        var staffDbContext = services.GetRequiredService<StaffDbContext>();
        var ordersDbContext = services.GetRequiredService<OrdersDbContext>();
        var demoOptions = services.GetRequiredService<IOptionsMonitor<DemoModeOptions>>().CurrentValue;

        await RunWithDemoSetupLockAsync(services, demoOptions, async () =>
        {
            if (migrate)
            {
                await auditDbContext.Database.MigrateAsync();
                await authDbContext.Database.MigrateAsync();
                await billingDbContext.Database.MigrateAsync();
                await tasksDbContext.Database.MigrateAsync();
                await catalogDbContext.Database.MigrateAsync();
                await tenantsDbContext.Database.MigrateAsync();
                await membershipsDbContext.Database.MigrateAsync();
                await customersDbContext.Database.MigrateAsync();
                await staffDbContext.Database.MigrateAsync();
                await ordersDbContext.Database.MigrateAsync();
            }

            if (seed)
            {
                await SeedAsync(services, seedReferenceData: true, demoOptions);
            }
        });

        return true;
    }

    public static async Task ApplyDatabaseSetupAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var options = services.GetRequiredService<IOptions<ApplicationOptions>>().Value;
        var demoOptions = services.GetRequiredService<IOptionsMonitor<DemoModeOptions>>().CurrentValue;

        if (!options.ApplyMigrationsOnStartup || (!app.Environment.IsDevelopment() && !demoOptions.Enabled))
        {
            return;
        }

        var auditDbContext = services.GetRequiredService<AuditDbContext>();
        var authDbContext = services.GetRequiredService<AuthDbContext>();
        var billingDbContext = services.GetRequiredService<BillingDbContext>();
        var tasksDbContext = services.GetRequiredService<TasksDbContext>();
        var catalogDbContext = services.GetRequiredService<CatalogDbContext>();
        var tenantsDbContext = services.GetRequiredService<TenantsDbContext>();
        var membershipsDbContext = services.GetRequiredService<MembershipsDbContext>();
        var customersDbContext = services.GetRequiredService<CustomersDbContext>();
        var staffDbContext = services.GetRequiredService<StaffDbContext>();
        var ordersDbContext = services.GetRequiredService<OrdersDbContext>();

        await RunWithDemoSetupLockAsync(services, demoOptions, async () =>
        {
            await auditDbContext.Database.MigrateAsync();
            await authDbContext.Database.MigrateAsync();
            await billingDbContext.Database.MigrateAsync();
            await tasksDbContext.Database.MigrateAsync();
            await catalogDbContext.Database.MigrateAsync();
            await tenantsDbContext.Database.MigrateAsync();
            await membershipsDbContext.Database.MigrateAsync();
            await customersDbContext.Database.MigrateAsync();
            await staffDbContext.Database.MigrateAsync();
            await ordersDbContext.Database.MigrateAsync();
            await SeedAsync(services, options.SeedReferenceData || demoOptions.Enabled, demoOptions);
        });
    }

    private static async Task SeedAsync(
        IServiceProvider services,
        bool seedReferenceData,
        DemoModeOptions demoOptions)
    {
        await services.GetRequiredService<OpenIddictSeeder>().SeedAsync(CancellationToken.None);

        if (!seedReferenceData && !demoOptions.Enabled)
        {
            return;
        }

        await services.GetRequiredService<IPublishedDemoSeedOrchestrator>()
            .SeedAsync(CancellationToken.None);
    }

    private static async Task RunWithDemoSetupLockAsync(
        IServiceProvider services,
        DemoModeOptions demoOptions,
        Func<Task> action)
    {
        var database = services.GetRequiredService<AuthDbContext>().Database;
        if (!demoOptions.Enabled || !database.IsRelational())
        {
            await action();
            return;
        }

        var connection = database.GetDbConnection();
        var closeConnection = connection.State == ConnectionState.Closed;
        if (closeConnection)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using (var acquire = connection.CreateCommand())
            {
                acquire.CommandText = $"SELECT pg_advisory_lock({DemoSetupLockId})";
                await acquire.ExecuteNonQueryAsync();
            }

            try
            {
                await action();
            }
            finally
            {
                await using var release = connection.CreateCommand();
                release.CommandText = $"SELECT pg_advisory_unlock({DemoSetupLockId})";
                await release.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            if (closeConnection)
            {
                await connection.CloseAsync();
            }
        }
    }
}
