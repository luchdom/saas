using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Infrastructure.Authentication;

public sealed class AuthSignInManager(
    UserManager<AuthUserEntity> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<AuthUserEntity> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<SignInManager<AuthUserEntity>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<AuthUserEntity> confirmation,
    IOptionsMonitor<DemoModeOptions> demoModeOptions,
    IPublishedDemoProfileCatalog profileCatalog)
    : SignInManager<AuthUserEntity>(
        userManager,
        contextAccessor,
        claimsFactory,
        optionsAccessor,
        logger,
        schemes,
        confirmation)
{
    public override async Task<bool> CanSignInAsync(AuthUserEntity user) =>
        profileCatalog.CanAuthenticate(user.Id, demoModeOptions.CurrentValue.Enabled) &&
        user.Status == Modules.Auth.AuthAccountStatus.Active &&
        await base.CanSignInAsync(user);
}
