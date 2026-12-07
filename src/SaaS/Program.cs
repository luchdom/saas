using FastEndpoints;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using SaaS.Infrastructure.Email;
using SaaS.Modules.Tenants.ProvisionPosShop;
using SaaS.Shared.Configuration;
using SaaS.Shared.Extensions;
using SaaS.Shared.Observability;

var builder = WebApplication.CreateBuilder(args);
if (args.Contains(ProvisionPosShopMaintenance.Command, StringComparer.OrdinalIgnoreCase))
{
    builder.Services.Configure<Microsoft.Extensions.Logging.Console.ConsoleLoggerOptions>(
        options => options.LogToStandardErrorThreshold = LogLevel.Trace);
}

RuntimePostgresConfiguration.AddFromEnvironment(builder.Configuration);

builder.Services
    .AddSaaSOptions(builder.Configuration)
    .AddSaaSDeployment(builder.Configuration)
    .AddSaaSObservability(builder.Configuration, builder.Environment)
    .AddSaaSEmail(builder.Configuration)
    .AddSaaSApplication()
    .AddSaaSPersistence(builder.Configuration, builder.Environment)
    .AddSaaSHealthChecks();

var app = builder.Build();

if (await app.TryRunMaintenanceCommandAsync(args))
{
    return;
}

app.MapGet("/", () => Results.Content(
    """
    <!DOCTYPE html>
    <html lang="en">
    <head>
      <meta charset="utf-8" />
      <meta name="viewport" content="width=device-width, initial-scale=1" />
      <title>SaaS Backend</title>
      <link rel="icon" href="data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 32 32'%3E%3Crect width='32' height='32' rx='8' fill='%23111827'/%3E%3Ctext x='16' y='21' text-anchor='middle' font-size='16' fill='%23ffffff' font-family='Segoe UI, sans-serif'%3ES%3C/text%3E%3C/svg%3E" />
      <style>
        body { font-family: "Segoe UI", sans-serif; margin: 2rem; color: #111827; }
        h1 { margin-bottom: 0.5rem; }
        p, li { line-height: 1.6; }
        code { background: #f3f4f6; padding: 0.1rem 0.35rem; border-radius: 0.25rem; }
      </style>
    </head>
    <body>
      <h1>SaaS Backend</h1>
      <p>The backend is running with the reference <code>Tasks</code> module.</p>
      <ul>
        <li><a href="/health/live">Liveness</a></li>
        <li><a href="/health">Health</a></li>
        <li><a href="/health/ready">Readiness</a></li>
        <li>Tasks API: <code>/api/tasks</code></li>
      </ul>
    </body>
    </html>
    """,
    "text/html"));

app.UseForwardedHeaders();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<SaaS.Infrastructure.Authentication.AssistedAccessResolutionMiddleware>();
app.UseAuthorization();
app.UseFastEndpoints();
app.MapRazorPages();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

await app.ApplyDatabaseSetupAsync();

app.Run();

public partial class Program;
