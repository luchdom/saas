using System.Text.Json;
using Microsoft.Extensions.Options;
using SaaS.Shared.Configuration;

namespace SaaS.Modules.Tenants.ProvisionPosShop;

public static class ProvisionPosShopMaintenance
{
    public const string Command = "--provision-pos-shop";

    public static async Task<int> RunAsync(WebApplication app, bool isExclusiveCommand)
    {
        var correlationId = Guid.NewGuid().ToString("N");
        ProvisionPosShopResult result;
        try
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;
            var options = app.Configuration.GetSection(ProvisionPosShopOptions.SectionName)
                .Get<ProvisionPosShopOptions>();
            if (!isExclusiveCommand || options is null || !options.IsValid())
            {
                result = new("invalid_configuration");
            }
            else if (services.GetRequiredService<IOptionsMonitor<DemoModeOptions>>().CurrentValue.Enabled)
            {
                result = new("demo_mode_unavailable");
            }
            else
            {
                result = await services.GetRequiredService<IPosShopProvisioner>()
                    .ProvisionAsync(options, correlationId, app.Lifetime.ApplicationStopping);
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            app.Logger.LogError("Shop setup failed with {FailureType} ({CorrelationId}).",
                error.GetType().Name, correlationId);
            result = new("provisioning_error");
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            status = result.Status,
            correlationId,
            tenantId = result.Shop?.TenantId,
            locationId = result.Shop?.LocationId,
            registerId = result.Shop?.RegisterId
        }));
        return result.ExitCode;
    }
}
