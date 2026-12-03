using System.Diagnostics;
using Npgsql;

namespace SaaS.Integration.Tests;

internal static class IntegrationPostgresFixture
{
    private static readonly Lazy<Task<string>> Catalog = new(() => PrepareAsync("catalog"));
    private static readonly Lazy<Task<string>> Tasks = new(() => PrepareAsync("tasks"));

    public static Task<string> PrepareDatabaseAsync(string fixture) => fixture switch
    {
        "catalog" => Catalog.Value,
        "tasks" => Tasks.Value,
        _ => throw new ArgumentOutOfRangeException(nameof(fixture))
    };

    private static async Task<string> PrepareAsync(string fixture)
    {
        var runId = Environment.GetEnvironmentVariable("SAAS_TEST_POSTGRES_RUN");
        var password = Environment.GetEnvironmentVariable("SAAS_TEST_POSTGRES_PASSWORD");
        if (!Guid.TryParseExact(runId, "N", out var run) || runId != run.ToString("N") ||
            !int.TryParse(Environment.GetEnvironmentVariable("SAAS_TEST_POSTGRES_PORT"), out var port) ||
            port is < 1 or > 65535 || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Run scripts/test-integration.ps1 to provision the disposable PostgreSQL fixture.");
        }

        var settings = new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1",
            Port = port,
            Database = $"saas_{fixture}_{runId}",
            Username = $"saas_{runId}",
            Password = password
        };
        await using var connection = new NpgsqlConnection(settings.ConnectionString);
        await connection.OpenAsync();
        await using var identity = new NpgsqlCommand("""
            SELECT current_database(), current_user, shobj_description(oid, 'pg_database')
            FROM pg_database WHERE datname = current_database()
            """, connection);
        await using var reader = await identity.ExecuteReaderAsync();
        if (connection.PostgreSqlVersion.Major != 16 || !await reader.ReadAsync() ||
            reader.GetString(0) != settings.Database || reader.GetString(1) != settings.Username ||
            reader.IsDBNull(2) || reader.GetString(2) != $"saas-integration:{runId}")
        {
            throw new InvalidOperationException("The database does not belong to this integration run.");
        }

        await RunMaintenanceAsync(settings, fixture == "catalog");
        return settings.ConnectionString;
    }

    private static async Task RunMaintenanceAsync(NpgsqlConnectionStringBuilder settings, bool seedCatalog)
    {
        var destination = new NpgsqlConnectionStringBuilder(settings.ConnectionString) { Password = null };
        var command = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            ArgumentList =
            {
                typeof(global::Program).Assembly.Location,
                $"--ConnectionStrings:DefaultConnection={destination.ConnectionString}",
                "--migrate"
            }
        };
        if (seedCatalog)
            command.ArgumentList.Add("--seed");

        // Program reads POSTGRES_* directly after loading configuration and can override the CLI connection.
        foreach (var name in new[] { "POSTGRES_DB", "POSTGRES_USER", "POSTGRES_PASSWORD", "SAAS_DEMO_PASSWORD" })
            command.Environment.Remove(name);
        command.Environment["PGPASSWORD"] = settings.Password;
        command.Environment["DOTNET_ENVIRONMENT"] = "Development";
        command.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        command.Environment["Application__ApplyMigrationsOnStartup"] = "false";
        command.Environment["Application__SeedReferenceData"] = seedCatalog.ToString();
        command.Environment["SAAS_DEMO_MODE"] = seedCatalog.ToString();
        command.Environment["POSTHOG_PROJECT_TOKEN"] = "";
        command.Environment["POSTHOG_HOST"] = "";
        if (seedCatalog)
            command.Environment["SAAS_DEMO_PASSWORD"] = $"Catalog!A1{Guid.NewGuid():N}";

        using var process = Process.Start(command) ?? throw new InvalidOperationException("Could not start SaaS migrations.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"SaaS database maintenance failed with exit code {process.ExitCode}.");
    }
}
