using Npgsql;

namespace SaaS.Shared.Configuration;

public static class RuntimePostgresConfiguration
{
    public static void AddFromEnvironment(ConfigurationManager configuration) =>
        AddFromValues(
            configuration,
            Environment.GetEnvironmentVariable("POSTGRES_DB"),
            Environment.GetEnvironmentVariable("POSTGRES_USER"),
            Environment.GetEnvironmentVariable("POSTGRES_PASSWORD"));

    public static void AddFromValues(
        ConfigurationManager configuration,
        string? database,
        string? username,
        string? password)
    {
        var values = new[] { database, username, password };
        if (values.All(value => value is null))
        {
            return;
        }

        if (values.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException(
                "POSTGRES_DB, POSTGRES_USER, and POSTGRES_PASSWORD must all be non-empty when any is provided.");
        }

        var connectionString = new NpgsqlConnectionStringBuilder
        {
            Host = "postgres",
            Port = 5432,
            Database = database,
            Username = username,
            Password = password
        }.ConnectionString;

        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connectionString
        });
    }
}
