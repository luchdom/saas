using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;

namespace SaaS.Shared.Observability;

public static class ObservabilityExtensions
{
    private const string ServiceName = "saas-api";

    public static IServiceCollection AddSaaSObservability(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var projectToken = configuration["POSTHOG_PROJECT_TOKEN"];
        var postHogHost = configuration["POSTHOG_HOST"];
        var deploymentEnvironment = configuration["POSTHOG_ENVIRONMENT"] ?? environment.EnvironmentName;
        var serviceVersion = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
        var logsEndpoint = ResolveLogsEndpoint(projectToken, postHogHost, environment.IsDevelopment());

        services.Configure<OpenTelemetryLoggerOptions>(options =>
        {
            options.IncludeFormattedMessage = true;
            options.IncludeScopes = true;
            options.ParseStateValues = true;
        });
        services.AddLogging(logging => logging.AddFilter<OpenTelemetryLoggerProvider>(
            (category, level) => IsSafeExportCategory(category) && level >= LogLevel.Information));

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(ServiceName, serviceVersion: serviceVersion)
                .AddAttributes([
                    new KeyValuePair<string, object>("deployment.environment.name", deploymentEnvironment)
                ]))
            .WithLogging(logging =>
            {
                if (logsEndpoint is null)
                {
                    return;
                }

                logging.AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = logsEndpoint;
                    exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
                    exporter.Headers = $"Authorization=Bearer {projectToken}";
                });
            });

        return services;
    }

    internal static bool IsSafeExportCategory(string? category)
    {
        return category is "SaaS.Shared.Observability.RequestLoggingMiddleware"
            or "SaaS.Shared.Exceptions.GlobalExceptionHandler";
    }

    internal static Uri? ResolveLogsEndpoint(
        string? projectToken,
        string? host,
        bool allowInsecureLoopback = false)
    {
        if (string.IsNullOrWhiteSpace(projectToken) && string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(projectToken)
            || !TryCreateLogsEndpoint(host, out var endpoint, allowInsecureLoopback))
        {
            throw new InvalidOperationException(
                "PostHog log export requires valid POSTHOG_PROJECT_TOKEN and POSTHOG_HOST environment variables.");
        }

        return endpoint;
    }

    internal static bool TryCreateLogsEndpoint(
        string? host,
        out Uri endpoint,
        bool allowInsecureLoopback = false)
    {
        endpoint = null!;
        if (!Uri.TryCreate(host, UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttps
                && !(allowInsecureLoopback && baseUri.Scheme == Uri.UriSchemeHttp && baseUri.IsLoopback)))
        {
            return false;
        }

        endpoint = new Uri(baseUri, "/i/v1/logs");
        return true;
    }
}
