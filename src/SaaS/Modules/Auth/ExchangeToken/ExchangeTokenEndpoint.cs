using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Auth.ExchangeToken;

public sealed class ExchangeTokenEndpoint(
    IOptionsMonitor<DemoModeOptions> demoModeOptions,
    IPublishedDemoProfileCatalog profileCatalog) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/connect/token");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            await HttpContext.ForbidAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            return;
        }

        var subject = result.Principal.FindFirst(OpenIddictConstants.Claims.Subject)?.Value;
        if (!profileCatalog.CanAuthenticate(subject, demoModeOptions.CurrentValue.Enabled))
        {
            await HttpContext.ForbidAsync(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] =
                        "The authorization grant is no longer available."
                }));
            return;
        }

        await HttpContext.SignInAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme, result.Principal);
    }
}
