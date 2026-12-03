using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using SaaS.Shared.Configuration;

namespace SaaS.Infrastructure.Authentication;

public sealed class OpenIddictSeeder(
    IOpenIddictApplicationManager applicationManager,
    IOpenIddictScopeManager scopeManager,
    IOptions<AuthenticationOptions> authenticationOptions)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await SeedScopesAsync(cancellationToken);
        await SeedWebClientAsync(cancellationToken);
    }

    private async Task SeedScopesAsync(CancellationToken cancellationToken)
    {
        await EnsureScopeAsync(OpenIddictScopeNames.Profile, "Access the signed-in profile", cancellationToken);
        await EnsureScopeAsync(OpenIddictScopeNames.Tasks, "Access the reference tasks module", cancellationToken);
        await EnsureScopeAsync(OpenIddictScopeNames.Tenant, "Access tenant-aware APIs", cancellationToken);
    }

    private async Task SeedWebClientAsync(CancellationToken cancellationToken)
    {
        var options = authenticationOptions.Value;
        var application = await applicationManager.FindByClientIdAsync(options.WebClientId, cancellationToken);
        var descriptor = CreateWebClientDescriptor(options);

        if (application is null)
        {
            await applicationManager.CreateAsync(descriptor, cancellationToken);
            return;
        }

        await applicationManager.UpdateAsync(application, descriptor, cancellationToken);
    }

    internal static OpenIddictApplicationDescriptor CreateWebClientDescriptor(AuthenticationOptions options)
    {
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = options.WebClientId,
            ClientType = OpenIddictConstants.ClientTypes.Public,
            ConsentType = OpenIddictConstants.ConsentTypes.Implicit,
            DisplayName = "SaaS Web"
        };

        descriptor.Permissions.UnionWith(
        [
            OpenIddictConstants.Permissions.Endpoints.Authorization,
            OpenIddictConstants.Permissions.Endpoints.EndSession,
            OpenIddictConstants.Permissions.Endpoints.Token,
            OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode,
            OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
            OpenIddictConstants.Permissions.ResponseTypes.Code,
            OpenIddictConstants.Permissions.Scopes.Email,
            OpenIddictConstants.Permissions.Scopes.Profile,
            OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictScopeNames.Tasks,
            OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictScopeNames.Tenant
        ]);

        foreach (var redirectUri in options.WebClientRedirectUris)
        {
            descriptor.RedirectUris.Add(new Uri(redirectUri));
        }

        foreach (var redirectUri in options.WebClientPostLogoutRedirectUris)
        {
            descriptor.PostLogoutRedirectUris.Add(new Uri(redirectUri));
        }

        descriptor.Requirements.Add(OpenIddictConstants.Requirements.Features.ProofKeyForCodeExchange);

        return descriptor;
    }

    private async Task EnsureScopeAsync(string name, string displayName, CancellationToken cancellationToken)
    {
        if (await scopeManager.FindByNameAsync(name, cancellationToken) is not null)
        {
            return;
        }

        await scopeManager.CreateAsync(new OpenIddictScopeDescriptor
        {
            Name = name,
            DisplayName = displayName,
            Resources =
            {
                "saas-api"
            }
        }, cancellationToken);
    }
}
