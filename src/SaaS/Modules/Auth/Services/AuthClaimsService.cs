using Ardalis.Result;
using OpenIddict.Abstractions;
using System.Security.Claims;
using OidcClaims = OpenIddict.Abstractions.OpenIddictConstants.Claims;
using OidcDestinations = OpenIddict.Abstractions.OpenIddictConstants.Destinations;

namespace SaaS.Modules.Auth.Services;

public sealed class AuthClaimsService
{
    public Result<ClaimsPrincipal> Enrich(
        AuthUser user,
        ClaimsPrincipal principal,
        DateTimeOffset now)
    {
        if (!user.CanSignIn(now) || principal.Identity is not ClaimsIdentity identity)
        {
            return Result<ClaimsPrincipal>.Forbidden();
        }

        SetClaim(identity, OidcClaims.Subject, user.Id);
        SetClaim(identity, OidcClaims.Name, user.DisplayName);
        SetClaim(identity, OidcClaims.Email, user.Email);

        foreach (var claim in identity.Claims)
        {
            claim.SetDestinations(claim.Type switch
            {
                OidcClaims.Subject or OidcClaims.Name or OidcClaims.Email or OidcClaims.Role =>
                    [OidcDestinations.AccessToken, OidcDestinations.IdentityToken],
                _ => []
            });
        }

        return Result<ClaimsPrincipal>.Success(principal);
    }

    private static void SetClaim(ClaimsIdentity identity, string type, string value)
    {
        foreach (var claim in identity.FindAll(type).ToArray())
        {
            identity.RemoveClaim(claim);
        }

        identity.AddClaim(new Claim(type, value));
    }
}
