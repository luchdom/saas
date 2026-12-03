using FastEndpoints;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

namespace SaaS.Modules.Auth.EndSession;

public sealed class EndSessionEndpoint : EndpointWithoutRequest
{
    public override void Configure()
    {
        Verbs(Http.GET, Http.POST);
        Routes("/connect/logout");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var request = HttpContext.GetOpenIddictServerRequest();
        if (request is null ||
            (string.IsNullOrWhiteSpace(request.IdTokenHint) &&
             (string.IsNullOrWhiteSpace(request.ClientId) || string.IsNullOrWhiteSpace(request.PostLogoutRedirectUri))))
        {
            await Send.ResultAsync(Results.BadRequest());
            return;
        }

        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        await Send.ResultAsync(Results.SignOut(
            new AuthenticationProperties { RedirectUri = request.PostLogoutRedirectUri },
            [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]));
    }

    internal static async Task SignOutWithOpenIddictAsync(HttpContext context)
    {
        await context.SignOutAsync(IdentityConstants.ApplicationScheme);
        await context.SignOutAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}
