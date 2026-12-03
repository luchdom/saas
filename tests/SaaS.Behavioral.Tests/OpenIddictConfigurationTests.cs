using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Auth.EndSession;
using SaaS.Testing;
using SaaSAuthenticationOptions = SaaS.Shared.Configuration.AuthenticationOptions;

namespace SaaS.Behavioral.Tests;

public sealed class OpenIddictConfigurationTests
{
    [Theory]
    [InlineData("https://accounts.example.test/", true)]
    [InlineData("https://accounts.example.test/auth", true)]
    [InlineData("ftp://accounts.example.test/", false)]
    [InlineData("https://user@accounts.example.test/", false)]
    [InlineData("https://accounts.example.test/?tenant=one", false)]
    [InlineData("https://accounts.example.test/#fragment", false)]
    [InlineData("/relative", false)]
    public void Issuer_validation_accepts_only_canonical_http_endpoints(
        string issuer,
        bool expected) =>
        Assert.Equal(expected, SaaSAuthenticationOptions.HasValidIssuer(issuer));

    [Fact]
    public void Server_configuration_preserves_end_session_pkce_and_scopes()
    {
        using var provider = OpenIddictTestServices.CreateProvider(Environments.Development);

        var server = provider.GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>().CurrentValue;
        var aspNetCore = provider.GetRequiredService<IOptionsMonitor<OpenIddictServerAspNetCoreOptions>>().CurrentValue;

        Assert.Contains(server.EndSessionEndpointUris, uri => uri.OriginalString == "/connect/logout");
        Assert.True(server.RequireProofKeyForCodeExchange);
        Assert.Contains(OpenIddictConstants.Scopes.OpenId, server.Scopes);
        Assert.Contains(OpenIddictConstants.Scopes.OfflineAccess, server.Scopes);
        Assert.Contains(OpenIddictConstants.Scopes.Email, server.Scopes);
        Assert.Contains(OpenIddictConstants.Scopes.Profile, server.Scopes);
        Assert.Contains(OpenIddictScopeNames.Tasks, server.Scopes);
        Assert.Contains(OpenIddictScopeNames.Tenant, server.Scopes);
        Assert.True(aspNetCore.EnableEndSessionEndpointPassthrough);
    }

    [Fact]
    public void Web_client_descriptor_preserves_code_flow_refresh_end_session_and_pkce()
    {
        var options = new SaaSAuthenticationOptions();

        var descriptor = OpenIddictSeeder.CreateWebClientDescriptor(options);

        Assert.Equal(options.WebClientId, descriptor.ClientId);
        Assert.Equal(OpenIddictConstants.ClientTypes.Public, descriptor.ClientType);
        Assert.Contains(OpenIddictConstants.Permissions.Endpoints.Authorization, descriptor.Permissions);
        Assert.Contains(OpenIddictConstants.Permissions.Endpoints.EndSession, descriptor.Permissions);
        Assert.Contains(OpenIddictConstants.Permissions.Endpoints.Token, descriptor.Permissions);
        Assert.Contains(OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode, descriptor.Permissions);
        Assert.Contains(OpenIddictConstants.Permissions.GrantTypes.RefreshToken, descriptor.Permissions);
        Assert.Contains(OpenIddictConstants.Permissions.ResponseTypes.Code, descriptor.Permissions);
        Assert.Contains(OpenIddictConstants.Requirements.Features.ProofKeyForCodeExchange, descriptor.Requirements);
        Assert.DoesNotContain(OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.OpenId, descriptor.Permissions);
        Assert.DoesNotContain(OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.OfflineAccess, descriptor.Permissions);
        Assert.Contains(new Uri(options.WebClientRedirectUris[0]), descriptor.RedirectUris);
        Assert.Contains(new Uri(options.WebClientPostLogoutRedirectUris[0]), descriptor.PostLogoutRedirectUris);
    }

    [Fact]
    public async Task End_session_handler_signs_out_with_the_openiddict_server_scheme()
    {
        var authentication = new RecordingAuthenticationService();
        await using var provider = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(authentication)
            .BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = provider };

        await EndSessionEndpoint.SignOutWithOpenIddictAsync(context);

        Assert.Equal(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme, authentication.SignOutScheme);
    }

    private sealed class RecordingAuthenticationService : IAuthenticationService
    {
        public string? SignOutScheme { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            SignOutScheme = scheme;
            return Task.CompletedTask;
        }
    }
}
