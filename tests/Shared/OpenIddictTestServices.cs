using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using SaaS.Shared.Extensions;

namespace SaaS.Testing;

internal static class OpenIddictTestServices
{
    internal static ServiceProvider CreateProvider(
        string environmentName,
        IDictionary<string, string?>? values = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values ?? CreateConfigurationValues())
            .Build();

        var environment = new TestWebHostEnvironment(environmentName);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IWebHostEnvironment>(environment);
        services.AddSaaSApplication();
        services.AddSaaSPersistence(configuration, environment);
        return services.BuildServiceProvider();
    }

    internal static Dictionary<string, string?> CreateConfigurationValues() => new()
    {
        ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=saas_test;Username=postgres;Password=postgres",
        ["Authentication:Issuer"] = "http://127.0.0.1:5078/",
        ["Authentication:WebClientId"] = "saas-web",
        ["Authentication:WebClientRedirectUris:0"] = "http://127.0.0.1:3000/auth/callback",
        ["Authentication:WebClientPostLogoutRedirectUris:0"] = "http://127.0.0.1:3000/"
    };

    private sealed class TestWebHostEnvironment(string environmentName) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = typeof(Program).Assembly.GetName().Name!;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = AppContext.BaseDirectory;
        public string EnvironmentName { get; set; } = environmentName;
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
