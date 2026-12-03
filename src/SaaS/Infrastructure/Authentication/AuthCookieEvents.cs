using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Infrastructure.Authentication;

public sealed class AuthCookieEvents(
    UserManager<AuthUserEntity> userManager,
    IOptionsMonitor<DemoModeOptions> demoModeOptions,
    IPublishedDemoProfileCatalog profileCatalog) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal is null)
        {
            return;
        }

        var user = await userManager.GetUserAsync(context.Principal);
        if (user is null || !UserCanRetainCookie(
                user.ToModel(),
                DateTimeOffset.UtcNow,
                demoModeOptions.CurrentValue.Enabled,
                profileCatalog))
        {
            context.RejectPrincipal();
        }
    }

    internal static bool UserCanRetainCookie(
        Modules.Auth.AuthUser user,
        DateTimeOffset now,
        bool demoModeEnabled,
        IPublishedDemoProfileCatalog profileCatalog) =>
        profileCatalog.CanAuthenticate(user.Id, demoModeEnabled) && user.CanSignIn(now);
}
