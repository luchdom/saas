using FastEndpoints;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using SaaS.Infrastructure.Authentication;

namespace SaaS.Modules.Auth.Authorize;

public sealed class AuthorizeEndpoint(AuthSignInManager signInManager) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/connect/authorize");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var openIdRequest = HttpContext.GetOpenIddictServerRequest();
        if (openIdRequest is null)
        {
            ThrowError("Invalid OpenIddict request.");
            return;
        }

        var cookie = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        var user = cookie.Succeeded && cookie.Principal is not null
            ? await signInManager.UserManager.GetUserAsync(cookie.Principal)
            : null;
        var authenticationTime = GetAuthenticationTime(cookie.Principal);
        var requiresFreshLogin = HasPrompt(OpenIddictConstants.PromptValues.Login) ||
            MaxAgeRequiresLogin(authenticationTime);

        if (user is null || !await signInManager.CanSignInAsync(user) || requiresFreshLogin)
        {
            if (HasPrompt(OpenIddictConstants.PromptValues.None))
            {
                await Send.ResultAsync(Results.Forbid(
                    new AuthenticationProperties(new Dictionary<string, string?>
                    {
                        [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.LoginRequired,
                        [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] =
                            "The user must sign in before authorization can continue."
                    }),
                    [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]));
                return;
            }

            await Send.ResultAsync(Results.Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = CurrentLocalUrl(HttpContext.Request, removeFreshLoginParameters: requiresFreshLogin)
                },
                [IdentityConstants.ApplicationScheme]));
            return;
        }

        var principal = await signInManager.CreateUserPrincipalAsync(user);
        if (authenticationTime is not null)
        {
            var claim = new Claim(
                OpenIddictConstants.Claims.AuthenticationTime,
                authenticationTime.Value.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64);
            claim.SetDestinations(OpenIddictConstants.Destinations.IdentityToken);
            ((ClaimsIdentity)principal.Identity!).AddClaim(claim);
        }
        principal.SetScopes(openIdRequest.GetScopes());
        principal.SetResources("saas-api");

        await Send.ResultAsync(Results.SignIn(
            principal,
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme));
    }

    private bool HasPrompt(string prompt) =>
        HttpContext.Request.Query[OpenIddictConstants.Parameters.Prompt]
            .ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Contains(prompt, StringComparer.Ordinal);

    private bool MaxAgeRequiresLogin(DateTimeOffset? authenticationTime) =>
        long.TryParse(
            HttpContext.Request.Query[OpenIddictConstants.Parameters.MaxAge],
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var seconds) &&
        seconds >= 0 &&
        (authenticationTime is null ||
            DateTimeOffset.UtcNow - authenticationTime.Value >= TimeSpan.FromSeconds(seconds));

    private static DateTimeOffset? GetAuthenticationTime(System.Security.Claims.ClaimsPrincipal? principal) =>
        long.TryParse(
            principal?.FindFirst(OpenIddictConstants.Claims.AuthenticationTime)?.Value,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : null;

    private static string CurrentLocalUrl(HttpRequest request, bool removeFreshLoginParameters)
    {
        if (!removeFreshLoginParameters)
        {
            return $"{request.PathBase}{request.Path}{request.QueryString}";
        }

        var query = request.Query.ToDictionary(
            item => item.Key,
            item => (string?)item.Value.ToString(),
            StringComparer.Ordinal);
        query.Remove(OpenIddictConstants.Parameters.MaxAge);
        if (query.TryGetValue(OpenIddictConstants.Parameters.Prompt, out var prompt))
        {
            var remaining = prompt?
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(value => !string.Equals(value, OpenIddictConstants.PromptValues.Login, StringComparison.Ordinal));
            var value = string.Join(' ', remaining ?? []);
            if (value.Length == 0)
            {
                query.Remove(OpenIddictConstants.Parameters.Prompt);
            }
            else
            {
                query[OpenIddictConstants.Parameters.Prompt] = value;
            }
        }

        return QueryHelpers.AddQueryString($"{request.PathBase}{request.Path}", query);
    }
}
