using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaaS.Shared.Extensions;
using SaaS.Shared.Configuration;
using Npgsql;

namespace SaaS.Behavioral.Tests;

public sealed class ForwardedHeadersTests
{
    private const string TrustedGateway = "172.31.107.1";

    [Fact]
    public async Task Trusted_gateway_restores_external_request_values()
    {
        var result = await SendAsync(
            TrustedGateway,
            forwardedFor: "203.0.113.9",
            forwardedHost: "api.example.test",
            forwardedProto: "https");

        Assert.Equal("https|api.example.test|203.0.113.9", result);
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("172.31.107.22")]
    [InlineData("192.168.10.5")]
    public async Task Every_non_gateway_source_has_forwarded_values_ignored(string remoteAddress)
    {
        var result = await SendAsync(
            remoteAddress,
            forwardedFor: "203.0.113.9",
            forwardedHost: "spoofed.example.test",
            forwardedProto: "https");

        Assert.Equal($"http|localhost|{IPAddress.Parse(remoteAddress)}", result);
    }

    [Fact]
    public async Task Trusted_gateway_processes_only_the_nearest_forwarded_element()
    {
        var result = await SendAsync(
            TrustedGateway,
            forwardedFor: "198.51.100.10, 198.51.100.20",
            forwardedHost: "spoofed.example.test, api.example.test",
            forwardedProto: "http, https");

        Assert.Equal("https|api.example.test|198.51.100.20", result);
    }

    private static async Task<string> SendAsync(
        string remoteAddress,
        string forwardedFor,
        string forwardedHost,
        string forwardedProto)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Deployment:TrustedProxyAddress"] = TrustedGateway
            })
            .Build();

        using var server = new TestServer(new WebHostBuilder()
            .ConfigureServices(services =>
            {
                services.AddLogging();
                services.AddSaaSDeployment(configuration);
            })
            .Configure(app =>
            {
                app.Use(async (context, next) =>
                {
                    context.Connection.RemoteIpAddress = IPAddress.Parse(remoteAddress);
                    await next();
                });
                app.UseForwardedHeaders();
                app.Run(async context =>
                    await context.Response.WriteAsync(
                        $"{context.Request.Scheme}|{context.Request.Host}|{context.Connection.RemoteIpAddress}"));
            }));

        using var client = server.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
        request.Headers.TryAddWithoutValidation("X-Forwarded-Host", forwardedHost);
        request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", forwardedProto);
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }
}

public sealed class RuntimePostgresConfigurationTests
{
    [Fact]
    public void Complete_environment_values_override_the_default_with_escaped_npgsql_values()
    {
        var configuration = new ConfigurationManager();
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=should-not-survive"
        });

        RuntimePostgresConfiguration.AddFromValues(
            configuration,
            "demo;database",
            "demo user",
            "quote=';password");

        var parsed = new NpgsqlConnectionStringBuilder(
            configuration.GetConnectionString("DefaultConnection"));
        Assert.Equal("postgres", parsed.Host);
        Assert.Equal(5432, parsed.Port);
        Assert.Equal("demo;database", parsed.Database);
        Assert.Equal("demo user", parsed.Username);
        Assert.Equal("quote=';password", parsed.Password);
    }

    [Fact]
    public void Entirely_absent_environment_preserves_existing_configuration()
    {
        var configuration = new ConfigurationManager();
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=existing"
        });

        RuntimePostgresConfiguration.AddFromValues(configuration, null, null, null);

        Assert.Equal("Host=existing", configuration.GetConnectionString("DefaultConnection"));
    }

    [Fact]
    public void Partial_environment_fails_without_disclosing_values()
    {
        var configuration = new ConfigurationManager();
        var exception = Assert.Throws<InvalidOperationException>(() =>
            RuntimePostgresConfiguration.AddFromValues(
                configuration,
                "sensitive-database-value",
                null,
                "sensitive-password-value"));

        Assert.Contains("POSTGRES_DB", exception.Message);
        Assert.DoesNotContain("sensitive-database-value", exception.ToString());
        Assert.DoesNotContain("sensitive-password-value", exception.ToString());
    }
}
