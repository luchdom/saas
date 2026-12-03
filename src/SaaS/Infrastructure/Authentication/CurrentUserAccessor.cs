using SaaS.Shared.Constants;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;
using System.Security.Claims;
using Microsoft.Extensions.Options;

namespace SaaS.Infrastructure.Authentication;

public interface ICurrentUserAccessor
{
    string? UserId { get; }
    string? DisplayName { get; }
}

public sealed class CurrentUserAccessor(
    IHttpContextAccessor httpContextAccessor,
    IWebHostEnvironment environment,
    IOptionsMonitor<DemoModeOptions> demoModeOptions,
    IPublishedDemoProfileCatalog profileCatalog)
    : ICurrentUserAccessor, IPlatformAccessAccessor, IAssistedAccessContextActivator
{
    private PlatformAccessContext? assistedContext;

    public string? UserId
    {
        get
        {
            var userId = httpContextAccessor.HttpContext?.User.FindFirst("sub")?.Value;
            if (!string.IsNullOrWhiteSpace(userId))
            {
                return profileCatalog.CanAuthenticate(userId, demoModeOptions.CurrentValue.Enabled)
                    ? userId
                    : null;
            }

            if (!environment.IsDevelopment() || demoModeOptions.CurrentValue.Enabled)
            {
                return null;
            }

            return httpContextAccessor.HttpContext?.Request.Headers[HeaderNames.DebugUserId]
                .FirstOrDefault();
        }
    }

    public string? DisplayName
    {
        get
        {
            var displayName = httpContextAccessor.HttpContext?.User.FindFirst("name")?.Value
                ?? httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.Name)?.Value;
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                return displayName.Trim();
            }

            return environment.IsDevelopment() && !demoModeOptions.CurrentValue.Enabled &&
                !string.IsNullOrWhiteSpace(UserId)
                    ? "Development user"
                    : null;
        }
    }

    public PlatformAccessContext? Current
    {
        get
        {
            if (assistedContext is not null)
            {
                return assistedContext;
            }

            var userId = UserId;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            return new PlatformAccessContext(userId, ResolveRole());
        }
    }

    public bool TryActivate(PlatformAccessContext context)
    {
        var authenticatedActorId = UserId;
        if (!context.IsAssisted ||
            string.IsNullOrWhiteSpace(authenticatedActorId) ||
            !string.Equals(authenticatedActorId, context.ActorUserId, StringComparison.Ordinal) ||
            assistedContext is not null && assistedContext != context)
        {
            return false;
        }

        assistedContext = context;
        return true;
    }

    private PlatformRole ResolveRole()
    {
        var httpContext = httpContextAccessor.HttpContext;
        var claimCandidates = (httpContext?.User.FindAll(ClaimTypes.Role).Select(claim => claim.Value) ?? [])
            .Concat(httpContext?.User.FindAll("role").Select(claim => claim.Value) ?? []);

        foreach (var candidate in claimCandidates)
        {
            if (TryParseRole(candidate, out var role))
            {
                return role;
            }
        }

        if (environment.IsDevelopment() && !demoModeOptions.CurrentValue.Enabled)
        {
            var debugRole = httpContext?.Request.Headers[HeaderNames.DebugPlatformRole].FirstOrDefault();
            if (TryParseRole(debugRole, out var role))
            {
                return role;
            }
        }

        return PlatformRole.User;
    }

    private static bool TryParseRole(string? value, out PlatformRole role)
    {
        role = PlatformRole.User;
        return !string.IsNullOrWhiteSpace(value) && Enum.TryParse(value, true, out role);
    }
}
