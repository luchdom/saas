using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Auth.Services;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Infrastructure.Authentication;

public sealed class AuthUserClaimsPrincipalFactory(
    UserManager<AuthUserEntity> userManager,
    RoleManager<AuthRoleEntity> roleManager,
    IOptions<IdentityOptions> optionsAccessor,
    AuthClaimsService claimsService,
    IOptionsMonitor<DemoModeOptions> demoModeOptions,
    IPublishedDemoProfileCatalog profileCatalog)
    : UserClaimsPrincipalFactory<AuthUserEntity, AuthRoleEntity>(
        userManager,
        roleManager,
        optionsAccessor)
{
    public override async Task<System.Security.Claims.ClaimsPrincipal> CreateAsync(AuthUserEntity user)
    {
        if (!profileCatalog.CanAuthenticate(user.Id, demoModeOptions.CurrentValue.Enabled) ||
            !user.ToModel().CanSignIn(DateTimeOffset.UtcNow))
        {
            throw new InvalidOperationException("The account cannot issue an authentication principal.");
        }

        var principal = await base.CreateAsync(user);
        var result = claimsService.Enrich(user.ToModel(), principal, DateTimeOffset.UtcNow);
        return result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException("The account cannot issue an authentication principal.");
    }
}
