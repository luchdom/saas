using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaaS.Shared.Extensions;

namespace SaaS.Integration.Tests;

public sealed class ForwardedHeadersTests
{
    [Fact]
    public void Configured_data_protection_path_receives_the_key_ring()
    {
        var path = Path.Combine(Path.GetTempPath(), $"saas-dp-{Guid.NewGuid():N}");
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Deployment:DataProtectionKeysPath"] = path
                })
                .Build();
            using var provider = new ServiceCollection()
                .AddLogging()
                .AddSaaSDeployment(configuration)
                .BuildServiceProvider();

            _ = provider.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("deployment-test")
                .Protect("probe");

            Assert.NotEmpty(Directory.GetFiles(path, "*.xml"));
        }
        finally
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
    }
}
