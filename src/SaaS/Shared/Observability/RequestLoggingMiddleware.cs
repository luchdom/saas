using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Shared.Observability;

public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(
        HttpContext context,
        ICurrentUserAccessor currentUser,
        ICurrentTenantAccessor currentTenant)
    {
        var stopwatch = Stopwatch.StartNew();
        await next(context);
        stopwatch.Stop();

        if (IsHealthPath(context.Request.Path))
        {
            return;
        }

        var tenantId = currentTenant.Current?.TenantId.ToString();
        var userIdHash = Pseudonymize(currentUser.UserId);

        logger.LogInformation(
            "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms for tenant {TenantId} and user {UserIdHash}",
            context.Request.Method,
            context.Request.Path.Value,
            context.Response.StatusCode,
            stopwatch.Elapsed.TotalMilliseconds,
            tenantId,
            userIdHash);
    }

    internal static bool IsHealthPath(PathString path)
    {
        return path.StartsWithSegments("/health");
    }

    internal static string? Pseudonymize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..16].ToLowerInvariant();
    }
}
