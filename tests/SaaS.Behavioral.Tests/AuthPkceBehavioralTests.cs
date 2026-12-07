using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Email;
using SaaS.Modules.Audit;
using SaaS.Modules.Audit.Data;
using SaaS.Modules.Audit.Data.Entities;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Billing.Data;
using SaaS.Modules.Billing.Data.Entities;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Customers.Data;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Staff.Data;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Modules.Tasks.Data;
using SaaS.Modules.Tasks.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;
using SaaS.Testing;

namespace SaaS.Behavioral.Tests;

public sealed class AuthPkceBehavioralTests
{
    private const string Password = "Correct-Horse-9!";
    private const string ReplacementPassword = "Replacement-Horse-8!";
    private const string GenericLoginError =
        "We couldn't sign you in with those details. Check them and try again.";

    [Fact]
    public async Task Account_pages_share_the_frozen_Aura_auth_composition_and_contained_theme_behavior()
    {
        await using var factory = new AuthWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        var routes = new[]
        {
            "/Account/Login",
            "/Account/Register",
            "/Account/ForgotPassword",
            "/Account/ResetPassword?userId=user&code=code",
            "/Account/VerifyEmail?userId=user&code=code"
        };

        foreach (var route in routes)
        {
            var html = await client.GetStringAsync(route);
            var decodedHtml = WebUtility.HtmlDecode(html);
            Assert.Contains("<main class=\"auth-shell\">", html);
            Assert.Contains("<section class=\"auth-col\" aria-label=\"SaaS account\">", html);
            Assert.Contains("<header class=\"auth-topbar\">", html);
            Assert.Contains("class=\"back-link\" href=\"https://client.example/\"", html);
            Assert.Contains("<section class=\"auth-card-wrap\" aria-labelledby=\"page-title\">", html);
            Assert.Contains("<aside class=\"brand-panel\" aria-hidden=\"true\">", html);
            Assert.Contains("Secure access to the right workspace, from one screen.", html);
            foreach (var boundaryClaim in new[]
                     {
                         "Credentials handled by hosted Identity",
                         "Authorization Code + PKCE",
                         "Server-owned tenant access",
                         "Role-aware workspace return",
                         "Credentials stay on the authorization server.",
                         "Authorization boundary"
                     })
            {
                Assert.Contains(boundaryClaim, decodedHtml);
            }
            foreach (var unsupportedClaim in new[]
                     {
                         "Everything your front desk needs",
                         "Sell in seconds",
                         "Scheduling built in",
                         "Memberships & tips",
                         "Reports that make sense",
                         "testimonial"
                     })
            {
                Assert.DoesNotContain(unsupportedClaim, decodedHtml, StringComparison.OrdinalIgnoreCase);
            }
            Assert.Contains(".auth-shell { display: grid; grid-template-columns: minmax(0,1fr) minmax(0,1fr);", html);
            Assert.Contains(".auth-card-wrap { width: 100%; max-width: 420px; }", html);
            Assert.Contains("@media (max-width: 1000px)", html);
            Assert.Single(Regex.Matches(html, "--aura-brand: #6c4bf6").Cast<Match>());
            Assert.Contains("html[data-theme=\"dark\"]", html);
            Assert.Contains("@media (prefers-reduced-motion: reduce)", html);
            Assert.Contains("id=\"account-theme-toggle\"", html);
            Assert.Contains("localStorage.getItem(\"saas-pos.theme.v1\")", html);
            Assert.Contains("localStorage.setItem(\"saas-pos.theme.v1\", nextTheme)", html);
            Assert.DoesNotContain("document.cookie", html, StringComparison.Ordinal);
            Assert.Contains(".brand-panel::before", html);
            Assert.Contains("radial-gradient(circle at 26% 18%", html, StringComparison.Ordinal);
            var shellScript = ScriptWithAttribute(html, "data-account-shell-script");
            Assert.Contains("input.type = reveal ? \"text\" : \"password\"", shellScript);
            Assert.DoesNotContain("fetch(", shellScript, StringComparison.Ordinal);
            Assert.DoesNotContain("window.location", shellScript, StringComparison.Ordinal);
            Assert.DoesNotContain("document.cookie", shellScript, StringComparison.Ordinal);
            Assert.DoesNotContain("analytics", shellScript, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("#14532d", html, StringComparison.OrdinalIgnoreCase);
        }

        var recoveryHtml = await client.GetStringAsync("/Account/ForgotPassword");
        Assert.Contains("aria-describedby=\"email-error\"", recoveryHtml);
        Assert.Contains("id=\"email-error\"", recoveryHtml);
        await AssertReturnToSignInAsync(client, recoveryHtml);

        var resetHtml = await client.GetStringAsync("/Account/ResetPassword?userId=user&code=code");
        Assert.Contains("aria-describedby=\"password-help password-error\"", resetHtml);
        Assert.Contains("aria-describedby=\"confirm-password-error\"", resetHtml);

        var failedVerification = await client.GetStringAsync("/Account/VerifyEmail");
        Assert.Contains("class=\"account-notice account-notice--danger\" role=\"alert\"", failedVerification);
        await AssertReturnToSignInAsync(client, failedVerification);
        var failedReset = await client.GetStringAsync("/Account/ResetPassword");
        Assert.Contains("class=\"account-notice account-notice--danger\" role=\"alert\"", failedReset);
        await AssertReturnToSignInAsync(client, failedReset);

        var informationalVerification = await client.GetStringAsync("/Account/Verify");
        await AssertReturnToSignInAsync(client, informationalVerification);

        var layoutHtml = await client.GetStringAsync("/Account/Login");
        Assert.Contains(".auth-logo .logo-dim { color: var(--aura-text-2); font-weight: 600; }", layoutHtml);
        Assert.Contains(".auth-sub, .account-intro { margin-top: 6px; color: var(--aura-text-2); font-size: 14px; line-height: normal; }", layoutHtml);
        Assert.Contains(".auth-switch { display: flex; height: 18px;", layoutHtml);
        Assert.Contains(".account-footer { margin-top: 20px; color: var(--aura-text-2);", layoutHtml);
        Assert.Contains(".auth-footer { padding: 18px 28px 22px; color: var(--aura-text-2);", layoutHtml);
        for (var scheme = 0; scheme < 2; scheme++)
        {
            AssertCssContrast(layoutHtml, "--aura-success-text", "--aura-success-tint", scheme, 4.5);
            AssertCssContrast(layoutHtml, "--aura-danger-text", "--aura-surface-2", scheme, 4.5);
            AssertCssContrast(layoutHtml, "--aura-on-brand", "--aura-brand", scheme, 4.5);
            AssertCssContrast(layoutHtml, "--aura-on-brand", "--aura-interactive-hover", scheme, 4.5);
            AssertCssContrast(layoutHtml, "--aura-interactive-hover", "--aura-surface", scheme, 4.5);
            AssertCssContrast(layoutHtml, "--aura-control-border", "--aura-surface-2", scheme, 3);
            AssertCssContrast(layoutHtml, "--aura-text-2", "--aura-background", scheme, 4.5);
        }
    }

    [Theory]
    [InlineData("https://client.example/")]
    [InlineData("http://127.0.0.1:3000/")]
    public async Task Account_back_link_uses_the_validated_configured_public_web_origin(string publicWebBaseUrl)
    {
        await using var factory = new AuthWebApplicationFactory(
            webClientPostLogoutRedirectUri: "https://logout.example/",
            webClientPublicUri: publicWebBaseUrl);
        using var client = factory.CreateHttpsClient();

        var html = await client.GetStringAsync("/Account/Login");
        var match = Regex.Match(
            html,
            "<a class=\"back-link\" href=\"(?<href>[^\"]+)\">",
            RegexOptions.CultureInvariant);

        Assert.True(match.Success, "The hosted account page did not render its public return link.");
        var href = WebUtility.HtmlDecode(match.Groups["href"].Value);
        Assert.Equal(publicWebBaseUrl, href);
        Assert.NotEqual(new Uri(client.BaseAddress!, "/").AbsoluteUri, href);
    }

    [Fact]
    public async Task Published_demo_selector_prefills_only_the_email_and_keeps_credentials_server_owned()
    {
        await using var factory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: "Development");
        using var client = factory.CreateHttpsClient();
        await factory.SeedDemoAsync();

        var verifier = new string('m', 64);
        var login = await OpenLoginAsync(client, AuthorizePath(verifier, "demo-selector"));
        AssertDemoSelectorMarkup(login.Html, factory.ProfileCatalog.LoginSelectorProfiles);
        Assert.Equal(factory.ProfileCatalog.LoginSelectorProfiles[0].Email, InputValue(login.Html, "Input_Email"));
        AssertDemoPasswordOmitted(login.Html);
        AssertEmptyInput(login.Html, "Input_Password");
        Assert.False(HasAutofocus(login.Html, "Input_Email"),
            "Demo mode must leave the selector first in keyboard order.");

        var invalid = await PostLoginAsync(client, login, "not-an-email", AuthWebApplicationFactory.DemoPassword);
        var invalidHtml = await invalid.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        Assert.Equal("not-an-email", InputValue(invalidHtml, "Input_Email"));
        AssertDemoPasswordOmitted(invalidHtml);
        AssertEmptyInput(invalidHtml, "Input_Password");
        Assert.True(HasInputValidationError(invalidHtml, "Input_Email"),
            "Invalid model state must retain the email validation error.");
        Assert.True(SelectedDemoProfile(invalidHtml) == "User",
            "Invalid model state should retain the default selector orientation for an unknown email.");

        var failed = await PostLoginAsync(client, login, factory.ProfileCatalog.LoginSelectorProfiles[0].Email, Password);
        var failedHtml = await AssertGenericLoginResponseAsync(failed);
        Assert.Equal(login.ReturnUrl, HiddenValue(failedHtml, "ReturnUrl"));
        Assert.Equal(factory.ProfileCatalog.LoginSelectorProfiles[0].Email, InputValue(failedHtml, "Input_Email"));
        AssertDemoPasswordOmitted(failedHtml);
        AssertEmptyInput(failedHtml, "Input_Password");
        Assert.True(SelectedDemoProfile(failedHtml) == "User",
            "A failed POST should retain only the matching selector orientation.");

        var browserSelectedRole = "Admin";
        var signedIn = await PostLoginAsync(
            client,
            await OpenLoginAsync(client, AuthorizePath(verifier, "demo-selector-authority")),
            factory.ProfileCatalog.LoginSelectorProfiles[0].Email,
            AuthWebApplicationFactory.DemoPassword,
            new Dictionary<string, string> { ["DemoProfile"] = browserSelectedRole });
        Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
        var authorization = await client.GetAsync(signedIn.Headers.Location);
        var code = Assert.Single(QueryHelpers.ParseQuery(authorization.Headers.Location!.Query)["code"]);
        var tokens = await ExchangeCodeAsync(client, code!, verifier);
        var accessToken = (await tokens.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("access_token").GetString()!;
        await AssertDemoApiAccessAsync(
            client,
            accessToken,
            "User",
            factory.ProfileCatalog.LoginSelectorProfiles[0].DisplayName);
    }

    [Fact]
    public async Task Local_demo_autofill_encodes_the_seeded_password_and_keeps_the_normal_sign_in_flow()
    {
        var demoPassword = $"Autofill-A9{Guid.NewGuid():N}\"&<>";
        await using var factory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: Environments.Development,
            demoPassword: demoPassword,
            useMutableDemoOptions: false,
            webClientPublicUri: "http://127.0.0.1:3000/",
            localDemoAutofillValue: "true");
        using var client = factory.CreateHttpsClient();
        await factory.SeedDemoAsync();

        using var response = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var html = await response.Content.ReadAsStringAsync();
        var credentialAttribute = Regex.Match(
            html, "<script[^>]*data-local-demo-autofill[^>]*data-credential=\"(?<credential>[^\"]+)\"");
        Assert.True(credentialAttribute.Success, "The local credential was not supplied.");
        Assert.True(WebUtility.HtmlDecode(credentialAttribute.Groups["credential"].Value) == demoPassword,
            "The HTML-encoded value must match the seeded password.");
        Assert.False(html.Contains(demoPassword, StringComparison.Ordinal),
            "The raw credential must never appear in the HTML.");
        Assert.Contains("data-fill-on-load=\"true\"", html);
        Assert.Contains("Filled credentials for Demo User", html);
        Assert.Contains("type=\"password\"", html);
        var script = ScriptWithAttribute(html, "data-local-demo-autofill");
        Assert.Contains("password.value = credential", script);
        Assert.Contains("addEventListener(\"change\"", script);
        Assert.DoesNotMatch("\\b(?:submit|requestSubmit|fetch|localStorage|sessionStorage|cookie)\\b", script);

        foreach (var route in new[] { "/Account/Register", "/Account/Verify", "/account/verify/" })
        {
            var accountHtml = await client.GetStringAsync(route);
            Assert.DoesNotContain("data-local-demo-autofill", accountHtml);
            Assert.False(WebUtility.HtmlDecode(accountHtml).Contains(demoPassword, StringComparison.Ordinal),
                "Registration and verification must omit the local demo credential.");
        }

        var verifier = new string('a', 64);
        var login = await OpenLoginAsync(client, AuthorizePath(verifier, "local-demo-autofill"));
        var email = factory.ProfileCatalog.LoginSelectorProfiles[0].Email;
        Assert.Equal(email, InputValue(login.Html, "Input_Email"));
        using var responseToLogin = await PostLoginAsync(client, login, email, demoPassword);
        Assert.Equal(HttpStatusCode.Redirect, responseToLogin.StatusCode);
        using var authorization = await client.GetAsync(responseToLogin.Headers.Location);
        var code = Assert.Single(QueryHelpers.ParseQuery(authorization.Headers.Location!.Query)["code"]);
        using var tokens = await ExchangeCodeAsync(client, code!, verifier);
        Assert.Equal(HttpStatusCode.OK, tokens.StatusCode);
        Assert.False(factory.Logs.Messages.Any(message => message.Contains(demoPassword, StringComparison.Ordinal)),
            "The local demo credential must never appear in application logs.");
    }

    [Theory]
    [InlineData(null, "Development", true, "https://localhost/", "http://127.0.0.1:3000/", "https://localhost/")]
    [InlineData("invalid", "Development", true, "https://localhost/", "http://127.0.0.1:3000/", "https://localhost/")]
    [InlineData("true", "Testing", true, "https://localhost/", "http://127.0.0.1:3000/", "https://localhost/")]
    [InlineData("true", "Development", false, "https://localhost/", "http://127.0.0.1:3000/", "https://localhost/")]
    [InlineData("true", "Development", true, "https://issuer.example/", "http://127.0.0.1:3000/", "https://issuer.example/")]
    [InlineData("true", "Development", true, "https://localhost/", "https://client.example/", "https://localhost/")]
    [InlineData("true", "Development", true, "https://localhost/", "http://127.0.0.1:3000/", "https://example.test/")]
    [InlineData("true", "Development", true, "https://localhost/", "http://127.0.0.1:3000/", "https://localhost:5078/")]
    [InlineData("true", "Development", true, "https://localhost/", "http://127.0.0.1:3000/", "http://localhost/")]
    public async Task Local_demo_autofill_omits_credentials_outside_its_local_gate(
        string? localDemoAutofillValue, string environment, bool demoMode, string issuer, string webOrigin, string requestOrigin)
    {
        await using var factory = new AuthWebApplicationFactory(
            demoMode: demoMode,
            environmentName: environment,
            demoPassword: AuthWebApplicationFactory.DemoPassword,
            useMutableDemoOptions: false,
            webClientPublicUri: webOrigin,
            localDemoAutofillValue: localDemoAutofillValue,
            issuer: issuer);
        using var client = factory.CreateHttpsClient();

        var html = await client.GetStringAsync(new Uri(new Uri(requestOrigin), "/Account/Login"));
        Assert.DoesNotContain("data-local-demo-autofill", html);
        AssertDemoPasswordOmitted(html);
        AssertEmptyInput(html, "Input_Password");
        if (demoMode)
            Assert.Contains("Filled email for Demo User", html);
    }

    [Fact]
    public async Task Published_demo_profiles_complete_isolated_pkce_sessions_with_server_derived_access()
    {
        await using var factory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: "Development");
        await factory.SeedDemoAsync();

        foreach (var profile in factory.ProfileCatalog.LoginSelectorProfiles)
        {
            using var client = factory.CreateHttpsClient();
            var verifier = new string(profile.PlatformRole[0], 64);
            var login = await OpenLoginAsync(client,
                AuthorizePath(verifier, $"demo-{profile.PlatformRole.ToLowerInvariant()}"));
            var signedIn = await PostLoginAsync(client, login, profile.Email, AuthWebApplicationFactory.DemoPassword);
            Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);

            var authorization = await client.GetAsync(signedIn.Headers.Location);
            var code = Assert.Single(QueryHelpers.ParseQuery(authorization.Headers.Location!.Query)["code"]);
            var tokens = await ExchangeCodeAsync(client, code!, verifier);
            Assert.Equal(HttpStatusCode.OK, tokens.StatusCode);
            var accessToken = (await tokens.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("access_token").GetString()!;

            await AssertDemoApiAccessAsync(client, accessToken, profile.PlatformRole, profile.DisplayName);
        }
    }

    [Fact]
    public async Task Assisted_access_transport_preserves_actor_effective_and_tenant_authority()
    {
        await using var factory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: "Development");
        await factory.SeedDemoAsync();
        using var supportClient = factory.CreateHttpsClient();
        using var adminClient = factory.CreateHttpsClient();
        var supportToken = await GetDemoAccessTokenAsync(factory, supportClient, "Support", 'v');
        var adminToken = await GetDemoAccessTokenAsync(factory, adminClient, "Admin", 'w');
        var activeTenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var otherTenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202");
        const string reason = "Investigate the reported tenant checkout failure";

        using (var tenantsRequest = BearerRequest(HttpMethod.Get, "/api/assisted-access/tenants", supportToken))
        using (var tenantsResponse = await supportClient.SendAsync(tenantsRequest))
        {
            Assert.Equal(HttpStatusCode.OK, tenantsResponse.StatusCode);
            var tenantsText = await tenantsResponse.Content.ReadAsStringAsync();
            using var tenants = JsonDocument.Parse(tenantsText);
            Assert.Equal(2, tenants.RootElement.GetArrayLength());
            Assert.DoesNotContain("Inactive Fixture", tenantsText, StringComparison.Ordinal);
        }

        using (var targetsRequest = BearerRequest(
                   HttpMethod.Get,
                   $"/api/assisted-access/tenants/{activeTenantId:D}/targets",
                   supportToken))
        using (var targetsResponse = await supportClient.SendAsync(targetsRequest))
        {
            Assert.Equal(HttpStatusCode.OK, targetsResponse.StatusCode);
            var targets = await targetsResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Contains(targets.EnumerateArray(), target =>
                target.GetProperty("userId").GetString() == "demo-user-001" &&
                target.GetProperty("tenantRole").GetString() == "Member");
            Assert.Contains(targets.EnumerateArray(), target =>
                target.GetProperty("userId").GetString() == "demo-owner-001" &&
                target.GetProperty("tenantRole").GetString() == "Owner");
            Assert.DoesNotContain(targets.EnumerateArray(), target =>
                target.GetProperty("platformRole").GetString() is "Support" or "Admin");
        }

        using (var corruptRoleScope = factory.Services.CreateScope())
        {
            var membership = corruptRoleScope.ServiceProvider.GetRequiredService<MembershipsDbContext>()
                .Memberships.Single(item =>
                    item.TenantId == activeTenantId && item.UserId == "demo-owner-001");
            membership.Role = "999";
            await corruptRoleScope.ServiceProvider.GetRequiredService<MembershipsDbContext>().SaveChangesAsync();
        }
        using (var corruptRoleRequest = BearerRequest(
                   HttpMethod.Get,
                   $"/api/assisted-access/tenants/{activeTenantId:D}/targets",
                   supportToken))
        using (var corruptRoleResponse = await supportClient.SendAsync(corruptRoleRequest))
        {
            Assert.Equal(HttpStatusCode.OK, corruptRoleResponse.StatusCode);
            var targets = await corruptRoleResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.DoesNotContain(targets.EnumerateArray(), target =>
                target.GetProperty("userId").GetString() == "demo-owner-001");
        }
        using (var restoreRoleScope = factory.Services.CreateScope())
        {
            var membership = restoreRoleScope.ServiceProvider.GetRequiredService<MembershipsDbContext>()
                .Memberships.Single(item =>
                    item.TenantId == activeTenantId && item.UserId == "demo-owner-001");
            membership.Role = "Owner";
            await restoreRoleScope.ServiceProvider.GetRequiredService<MembershipsDbContext>().SaveChangesAsync();
        }

        var startRequest = BearerRequest(HttpMethod.Post, "/api/assisted-access/sessions", supportToken);
        startRequest.Content = JsonContent.Create(new
        {
            tenantId = activeTenantId,
            targetUserId = "demo-user-001",
            reason,
            durationMinutes = 10
        });
        using var startResponse = await supportClient.SendAsync(startRequest);
        Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);
        var start = await startResponse.Content.ReadFromJsonAsync<JsonElement>();
        var sessionId = start.GetProperty("sessionId").GetGuid();

        using (var statusRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/assisted-access/session",
                   supportToken,
                   sessionId))
        using (var statusResponse = await supportClient.SendAsync(statusRequest))
        {
            Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
            var statusText = await statusResponse.Content.ReadAsStringAsync();
            using var status = JsonDocument.Parse(statusText);
            Assert.Equal("Support", status.RootElement.GetProperty("actor").GetProperty("platformRole").GetString());
            Assert.Equal("demo-support-001", status.RootElement.GetProperty("actor").GetProperty("userId").GetString());
            Assert.Equal("demo-user-001", status.RootElement.GetProperty("effective").GetProperty("userId").GetString());
            Assert.Equal("Member", status.RootElement.GetProperty("effective").GetProperty("tenantRole").GetString());
            Assert.True(status.RootElement.GetProperty("canExit").GetBoolean());
            Assert.DoesNotContain(reason, statusText, StringComparison.Ordinal);
        }

        using (var meRequest = AssistedRequest(HttpMethod.Get, "/api/me", supportToken, sessionId))
        using (var meResponse = await supportClient.SendAsync(meRequest))
        {
            Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
            var me = await meResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("demo-user-001", me.GetProperty("userId").GetString());
            Assert.Equal("Demo User", me.GetProperty("accountDisplayName").GetString());
            Assert.Equal("demo-support-001", me.GetProperty("actor").GetProperty("userId").GetString());
            Assert.Equal("demo-user-001", me.GetProperty("effective").GetProperty("userId").GetString());
            Assert.True(me.GetProperty("isAssisted").GetBoolean());
        }

        using (var membershipsRequest = AssistedRequest(HttpMethod.Get, "/api/me/tenants", supportToken, sessionId))
        using (var membershipsResponse = await supportClient.SendAsync(membershipsRequest))
        {
            Assert.Equal(HttpStatusCode.OK, membershipsResponse.StatusCode);
            var memberships = await membershipsResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(2, memberships.GetArrayLength());
        }

        using (var tenantRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/me/current-tenant",
                   supportToken,
                   sessionId,
                   activeTenantId))
        using (var tenantResponse = await supportClient.SendAsync(tenantRequest))
        {
            Assert.Equal(HttpStatusCode.OK, tenantResponse.StatusCode);
            var tenant = await tenantResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Member", tenant.GetProperty("tenantRole").GetString());
            Assert.Equal("demo-user-001", tenant.GetProperty("userId").GetString());
        }

        using (var wrongTenantRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/me/current-tenant",
                   supportToken,
                   sessionId,
                   otherTenantId))
        using (var wrongTenantResponse = await supportClient.SendAsync(wrongTenantRequest))
        {
            Assert.Equal(HttpStatusCode.Forbidden, wrongTenantResponse.StatusCode);
        }

        using (var adminSurfaceRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/admin/tenants",
                   supportToken,
                   sessionId))
        using (var adminSurfaceResponse = await supportClient.SendAsync(adminSurfaceRequest))
        {
            Assert.Equal(HttpStatusCode.Forbidden, adminSurfaceResponse.StatusCode);
        }

        var nestedRequest = AssistedRequest(
            HttpMethod.Post,
            "/api/assisted-access/sessions",
            supportToken,
            sessionId);
        nestedRequest.Content = JsonContent.Create(new
        {
            tenantId = activeTenantId,
            targetUserId = "demo-owner-001",
            reason,
            durationMinutes = 10
        });
        using (var nestedResponse = await supportClient.SendAsync(nestedRequest))
        {
            Assert.Equal(HttpStatusCode.Forbidden, nestedResponse.StatusCode);
        }

        using (var wrongActorRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/assisted-access/session",
                   adminToken,
                   sessionId))
        using (var wrongActorResponse = await adminClient.SendAsync(wrongActorRequest))
        {
            Assert.Equal(HttpStatusCode.Forbidden, wrongActorResponse.StatusCode);
            Assert.Empty(await wrongActorResponse.Content.ReadAsStringAsync());
        }

        using (var ownerStatusRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/assisted-access/session",
                   supportToken,
                   sessionId))
        using (var ownerStatusResponse = await supportClient.SendAsync(ownerStatusRequest))
        {
            Assert.Equal(HttpStatusCode.OK, ownerStatusResponse.StatusCode);
        }

        using (var forgedRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/assisted-access/session",
                   supportToken,
                   Guid.NewGuid()))
        using (var forgedResponse = await supportClient.SendAsync(forgedRequest))
        {
            Assert.Equal(HttpStatusCode.Forbidden, forgedResponse.StatusCode);
            Assert.Empty(await forgedResponse.Content.ReadAsStringAsync());
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var endRequest = AssistedRequest(
                HttpMethod.Delete,
                "/api/assisted-access/session",
                supportToken,
                sessionId);
            using var endResponse = await supportClient.SendAsync(endRequest);
            Assert.Equal(HttpStatusCode.OK, endResponse.StatusCode);
            Assert.Equal("Ended", (await endResponse.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("status").GetString());
        }

        var adminRoleSessionId = await StartAssistedSessionAsync(
            supportClient,
            supportToken,
            otherTenantId,
            "demo-user-001",
            10);
        using (var adminRoleStatusRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/assisted-access/session",
                   supportToken,
                   adminRoleSessionId))
        using (var adminRoleStatusResponse = await supportClient.SendAsync(adminRoleStatusRequest))
        {
            Assert.Equal(HttpStatusCode.OK, adminRoleStatusResponse.StatusCode);
            var status = await adminRoleStatusResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Admin", status.GetProperty("effective").GetProperty("tenantRole").GetString());
        }
        using (var adminRoleEndRequest = AssistedRequest(
                   HttpMethod.Delete,
                   "/api/assisted-access/session",
                   supportToken,
                   adminRoleSessionId))
        using (var adminRoleEndResponse = await supportClient.SendAsync(adminRoleEndRequest))
        {
            Assert.Equal(HttpStatusCode.OK, adminRoleEndResponse.StatusCode);
        }

        var adminStartRequest = BearerRequest(HttpMethod.Post, "/api/assisted-access/sessions", adminToken);
        adminStartRequest.Content = JsonContent.Create(new
        {
            tenantId = activeTenantId,
            targetUserId = "demo-owner-001",
            reason,
            durationMinutes = 10
        });
        using var adminStartResponse = await adminClient.SendAsync(adminStartRequest);
        Assert.Equal(HttpStatusCode.OK, adminStartResponse.StatusCode);
        var adminSessionId = (await adminStartResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("sessionId").GetGuid();
        using (var adminStatusRequest = AssistedRequest(
                   HttpMethod.Get,
                   "/api/assisted-access/session",
                   adminToken,
                   adminSessionId))
        using (var adminStatusResponse = await adminClient.SendAsync(adminStatusRequest))
        {
            Assert.Equal(HttpStatusCode.OK, adminStatusResponse.StatusCode);
            var adminStatus = await adminStatusResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Admin", adminStatus.GetProperty("actor").GetProperty("platformRole").GetString());
            Assert.Equal("Owner", adminStatus.GetProperty("effective").GetProperty("tenantRole").GetString());
        }

        Assert.DoesNotContain(factory.Logs.Messages, message =>
            message.Contains(reason, StringComparison.Ordinal) ||
            message.Contains(sessionId.ToString("D"), StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Assisted_access_audit_history_is_bounded_and_reauthorized()
    {
        await using var factory = new AuthWebApplicationFactory(demoMode: true, environmentName: "Development");
        await factory.SeedDemoAsync();
        using var support = factory.CreateHttpsClient(); using var admin = factory.CreateHttpsClient();
        using var owner = factory.CreateHttpsClient(); using var user = factory.CreateHttpsClient();
        var supportToken = await GetDemoAccessTokenAsync(factory, support, "Support", 'a');
        var adminToken = await GetDemoAccessTokenAsync(factory, admin, "Admin", 'b');
        var ownerToken = await GetDemoAccessTokenAsync(factory, owner, "User", 'c', "demo-owner-001");
        var userToken = await GetDemoAccessTokenAsync(factory, user, "User", 'd');
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var otherTenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202");
        var supportSession = await StartAssistedSessionAsync(support, supportToken, tenantId, "demo-user-001", 10);
        using (var end = AssistedRequest(HttpMethod.Delete, "/api/assisted-access/session", supportToken, supportSession))
            Assert.Equal(HttpStatusCode.OK, (await support.SendAsync(end)).StatusCode);
        var adminSession = await StartAssistedSessionAsync(admin, adminToken, tenantId, "demo-owner-001", 10);

        using var supportList = BearerRequest(HttpMethod.Get, "/api/assisted-access/audit-history", supportToken);
        supportList.Headers.Add("X-Tenant-Id", otherTenantId.ToString("D"));
        using var supportResponse = await support.SendAsync(supportList); var supportText = await supportResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, supportResponse.StatusCode); Assert.DoesNotContain("demo-", supportText, StringComparison.Ordinal);
        Assert.DoesNotContain("sessionId", supportText, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("correlationId", supportText, StringComparison.OrdinalIgnoreCase);
        using var supportJson = JsonDocument.Parse(supportText); var supportItem = Assert.Single(supportJson.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal("Demo Support", supportItem.GetProperty("actor").GetProperty("displayName").GetString());
        Assert.Equal("Ended", supportItem.GetProperty("outcome").GetString()); var supportRecord = supportItem.GetProperty("recordId").GetGuid();
        using (var adminList = BearerRequest(HttpMethod.Get, "/api/assisted-access/audit-history", adminToken))
        using (var adminResponse = await admin.SendAsync(adminList)) { Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode); var row = Assert.Single((await adminResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray()); Assert.Equal("Demo Admin", row.GetProperty("actor").GetProperty("displayName").GetString()); }
        using (var detailRequest = BearerRequest(HttpMethod.Get, $"/api/assisted-access/audit-history/{supportRecord:D}", supportToken))
        using (var detailResponse = await support.SendAsync(detailRequest)) { Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode); Assert.Contains("Investigate the reported", await detailResponse.Content.ReadAsStringAsync()); }
        using (var foreignDetail = BearerRequest(HttpMethod.Get, $"/api/assisted-access/audit-history/{supportRecord:D}", adminToken))
            Assert.Equal(HttpStatusCode.Forbidden, (await admin.SendAsync(foreignDetail)).StatusCode);
        using (var actorOverride = BearerRequest(HttpMethod.Get, $"/api/assisted-access/audit-history?actorKey={supportRecord:D}", supportToken))
            Assert.Equal(HttpStatusCode.Forbidden, (await support.SendAsync(actorOverride)).StatusCode);

        foreach (var tenant in new[] { tenantId, otherTenantId })
        {
            using var denied = BearerRequest(HttpMethod.Get, "/api/assisted-access/audit-history", userToken); denied.Headers.Add("X-Tenant-Id", tenant.ToString("D"));
            Assert.Equal(HttpStatusCode.Forbidden, (await user.SendAsync(denied)).StatusCode);
        }
        using (var assisted = AssistedRequest(HttpMethod.Get, "/api/assisted-access/audit-history", adminToken, adminSession))
            Assert.Equal(HttpStatusCode.Forbidden, (await admin.SendAsync(assisted)).StatusCode);

        using var ownerList = BearerRequest(HttpMethod.Get, "/api/assisted-access/audit-history", ownerToken); ownerList.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        using var ownerResponse = await owner.SendAsync(ownerList); Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
        var ownerJson = await ownerResponse.Content.ReadFromJsonAsync<JsonElement>(); Assert.Equal(2, ownerJson.GetProperty("items").GetArrayLength());
        var targetKey = ownerJson.GetProperty("targets").EnumerateArray()
            .Single(item => item.GetProperty("label").GetString() == "Demo User").GetProperty("key").GetGuid();
        using (var filtered = BearerRequest(HttpMethod.Get, $"/api/assisted-access/audit-history?targetKey={targetKey:D}&outcome=Ended", ownerToken))
        { filtered.Headers.Add("X-Tenant-Id", tenantId.ToString("D")); var response = await owner.SendAsync(filtered); Assert.Equal(HttpStatusCode.OK, response.StatusCode); Assert.Single((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray()); }
        using (var invalid = BearerRequest(HttpMethod.Get, $"/api/assisted-access/audit-history?targetKey={Guid.NewGuid():D}", ownerToken))
        { invalid.Headers.Add("X-Tenant-Id", tenantId.ToString("D")); Assert.Equal(HttpStatusCode.Forbidden, (await owner.SendAsync(invalid)).StatusCode); }
        using (var invalidPage = BearerRequest(HttpMethod.Get, "/api/assisted-access/audit-history?page=101", ownerToken))
        { invalidPage.Headers.Add("X-Tenant-Id", tenantId.ToString("D")); Assert.Equal(HttpStatusCode.BadRequest, (await owner.SendAsync(invalidPage)).StatusCode); }
        using (var otherTenant = BearerRequest(HttpMethod.Get, "/api/assisted-access/audit-history", ownerToken))
        { otherTenant.Headers.Add("X-Tenant-Id", otherTenantId.ToString("D")); Assert.Equal(HttpStatusCode.Forbidden, (await owner.SendAsync(otherTenant)).StatusCode); }
        using (var invalidRange = BearerRequest(HttpMethod.Get, $"/api/assisted-access/audit-history?fromUtc={Uri.EscapeDataString(DateTimeOffset.UtcNow.ToString("O"))}&toUtc={Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(-1).ToString("O"))}", ownerToken))
        { invalidRange.Headers.Add("X-Tenant-Id", tenantId.ToString("D")); Assert.Equal(HttpStatusCode.BadRequest, (await owner.SendAsync(invalidRange)).StatusCode); }

        using (var scope = factory.Services.CreateScope())
        {
            var auth = scope.ServiceProvider.GetRequiredService<AuthDbContext>(); auth.Users.Single(item => item.Id == "demo-user-001").Status = AuthAccountStatus.Disabled; await auth.SaveChangesAsync();
        }
        using var fallbackList = BearerRequest(HttpMethod.Get, "/api/assisted-access/audit-history", ownerToken); fallbackList.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        Assert.Contains("Unavailable account", await (await owner.SendAsync(fallbackList)).Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public void Assisted_access_audit_lifecycle_canonicalizes_revocation_and_rejects_mismatch()
    {
        var now = DateTimeOffset.UtcNow; var sessionId = Guid.NewGuid(); var tenantId = Guid.NewGuid();
        AuditEvent Event(string action, AuditOutcome outcome, string target = "target") => new(Guid.NewGuid(), "actor", target, tenantId, action, outcome, "trace", now, sessionId, "Investigate customer checkout failure", now.AddMinutes(10));
        var root = Event(AuditActions.AssistedAccessRequested, AuditOutcome.Succeeded);
        var started = Event(AuditActions.AssistedAccessStarted, AuditOutcome.Succeeded);
        var denied = Event(AuditActions.AssistedAccessDenied, AuditOutcome.Denied);
        Assert.True(AssistedAccessAuditLifecycle.TryGetOutcome(new(root, [root, started, denied]), out var outcome, out var revoked));
        Assert.Equal(AssistedAccessAuditOutcome.Denied, outcome); Assert.True(revoked);
        Assert.False(AssistedAccessAuditLifecycle.TryGetOutcome(new(root, [root, started, denied with { TargetUserId = "other" }]), out _, out _));
    }

    [Fact]
    public async Task Assisted_access_header_requires_the_original_bearer_and_is_bounded()
    {
        await using var factory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: "Development");
        await factory.SeedDemoAsync();
        using var client = factory.CreateHttpsClient();
        var supportToken = await GetDemoAccessTokenAsync(factory, client, "Support", 'x');
        var forgedSessionId = Guid.NewGuid();

        using (var unsafeTargetRequest = BearerRequest(
                   HttpMethod.Post,
                   "/api/assisted-access/sessions",
                   supportToken))
        {
            unsafeTargetRequest.Content = JsonContent.Create(new
            {
                tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"),
                targetUserId = "token=short\r\nvalue",
                reason = "Investigate the reported tenant checkout failure",
                durationMinutes = 10
            });
            using var response = await client.SendAsync(unsafeTargetRequest);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        using (var unknownTargetRequest = BearerRequest(
                   HttpMethod.Post,
                   "/api/assisted-access/sessions",
                   supportToken))
        {
            unknownTargetRequest.Content = JsonContent.Create(new
            {
                tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"),
                targetUserId = "not-an-account",
                reason = "Investigate the reported tenant checkout failure",
                durationMinutes = 10
            });
            using var response = await client.SendAsync(unknownTargetRequest);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        using (var auditScope = factory.Services.CreateScope())
        {
            Assert.DoesNotContain(
                auditScope.ServiceProvider.GetRequiredService<AuditDbContext>().AuditEvents,
                auditEvent => auditEvent.AssistedAccessSessionId != null);
        }

        using (var cookieOnlyControl = new HttpRequestMessage(
                   HttpMethod.Get,
                   "/api/assisted-access/tenants"))
        using (var response = await client.SendAsync(cookieOnlyControl))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using (var debugOnlyControl = new HttpRequestMessage(
                   HttpMethod.Get,
                   "/api/assisted-access/tenants"))
        {
            debugOnlyControl.Headers.Add("X-Debug-User-Id", "demo-support-001");
            debugOnlyControl.Headers.Add("X-Debug-Platform-Role", "Support");
            using var response = await client.SendAsync(debugOnlyControl);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using (var cookieOnly = new HttpRequestMessage(HttpMethod.Get, "/api/assisted-access/session"))
        {
            cookieOnly.Headers.Add("X-Assisted-Access-Session", forgedSessionId.ToString("D"));
            using var response = await client.SendAsync(cookieOnly);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using (var debugOnly = new HttpRequestMessage(HttpMethod.Get, "/api/assisted-access/session"))
        {
            debugOnly.Headers.Add("X-Assisted-Access-Session", forgedSessionId.ToString("D"));
            debugOnly.Headers.Add("X-Debug-User-Id", "demo-support-001");
            debugOnly.Headers.Add("X-Debug-Platform-Role", "Support");
            using var response = await client.SendAsync(debugOnly);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using (var malformedBearer = new HttpRequestMessage(HttpMethod.Get, "/api/assisted-access/session"))
        {
            malformedBearer.Headers.Authorization = new("Bearer", "not-a-token");
            malformedBearer.Headers.Add("X-Assisted-Access-Session", forgedSessionId.ToString("D"));
            using var response = await client.SendAsync(malformedBearer);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using (var missingHeader = BearerRequest(HttpMethod.Get, "/api/assisted-access/session", supportToken))
        using (var response = await client.SendAsync(missingHeader))
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        using (var malformedHeader = BearerRequest(HttpMethod.Get, "/api/assisted-access/session", supportToken))
        {
            malformedHeader.Headers.Add("X-Assisted-Access-Session", "not-a-guid");
            using var response = await client.SendAsync(malformedHeader);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        using (var multipleHeader = BearerRequest(HttpMethod.Get, "/api/assisted-access/session", supportToken))
        {
            multipleHeader.Headers.TryAddWithoutValidation(
                "X-Assisted-Access-Session",
                [forgedSessionId.ToString("D"), Guid.NewGuid().ToString("D")]);
            using var response = await client.SendAsync(multipleHeader);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [Fact]
    public async Task Assisted_access_resolution_fails_closed_after_expiry_or_membership_removal()
    {
        var clock = new ManualTestTimeProvider(
            new DateTimeOffset(2026, 8, 10, 12, 0, 0, TimeSpan.Zero));
        await using (var expiryFactory = new AuthWebApplicationFactory(
                         demoMode: true,
                         environmentName: "Development",
                         timeProvider: clock))
        {
            await expiryFactory.SeedDemoAsync();
            using var client = expiryFactory.CreateHttpsClient();
            var token = await GetDemoAccessTokenAsync(expiryFactory, client, "Support", 'y');
            var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
            var sessionId = await StartAssistedSessionAsync(
                client,
                token,
                tenantId,
                "demo-user-001",
                1);

            clock.Advance(TimeSpan.FromMinutes(1));
            using var statusRequest = AssistedRequest(
                HttpMethod.Get,
                "/api/assisted-access/session",
                token,
                sessionId);
            using var statusResponse = await client.SendAsync(statusRequest);
            Assert.Equal(HttpStatusCode.Forbidden, statusResponse.StatusCode);

            using var scope = expiryFactory.Services.CreateScope();
            var audit = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
            Assert.Single(audit.AuditEvents, item =>
                item.AssistedAccessSessionId == sessionId &&
                item.Action == AuditActions.AssistedAccessExpired);
        }

        await using (var membershipFactory = new AuthWebApplicationFactory(
                         demoMode: true,
                         environmentName: "Development"))
        {
            await membershipFactory.SeedDemoAsync();
            using var client = membershipFactory.CreateHttpsClient();
            var token = await GetDemoAccessTokenAsync(membershipFactory, client, "Support", 'z');
            var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
            var sessionId = await StartAssistedSessionAsync(
                client,
                token,
                tenantId,
                "demo-user-001",
                10);

            using (var mutationScope = membershipFactory.Services.CreateScope())
            {
                var memberships = mutationScope.ServiceProvider.GetRequiredService<MembershipsDbContext>();
                var membership = await memberships.Memberships.SingleAsync(item =>
                    item.TenantId == tenantId && item.UserId == "demo-user-001");
                memberships.Memberships.Remove(membership);
                await memberships.SaveChangesAsync();
            }

            using var statusRequest = AssistedRequest(
                HttpMethod.Get,
                "/api/assisted-access/session",
                token,
                sessionId);
            using var statusResponse = await client.SendAsync(statusRequest);
            Assert.Equal(HttpStatusCode.Forbidden, statusResponse.StatusCode);

            using var auditScope = membershipFactory.Services.CreateScope();
            var audit = auditScope.ServiceProvider.GetRequiredService<AuditDbContext>();
            Assert.Single(audit.AuditEvents, item =>
                item.AssistedAccessSessionId == sessionId &&
                item.Action == AuditActions.AssistedAccessDenied);
        }
    }

    [Fact]
    public async Task Demo_mode_omits_all_material_when_disabled_or_request_options_are_inconsistent()
    {
        await using var disabledFactory = new AuthWebApplicationFactory();
        using var disabledClient = disabledFactory.CreateHttpsClient();
        var disabledHtml = await disabledClient.GetStringAsync("/Account/Login");
        AssertNoDemoMaterial(
            disabledHtml,
            AuthWebApplicationFactory.DemoPassword,
            disabledFactory.ProfileCatalog.Profiles);
        Assert.DoesNotContain("data-demo-selector-script", disabledHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("data-account-shell-script", disabledHtml, StringComparison.OrdinalIgnoreCase);
        Assert.True(HasAutofocus(disabledHtml, "Input_Email"),
            "Non-demo login must retain email autofocus.");

        await using var disabledWithPasswordFactory = new AuthWebApplicationFactory(
            demoMode: false,
            demoPassword: AuthWebApplicationFactory.DemoPassword);
        using var disabledWithPasswordClient = disabledWithPasswordFactory.CreateHttpsClient();
        var disabledWithPasswordHtml = await disabledWithPasswordClient.GetStringAsync("/Account/Login");
        AssertNoDemoMaterial(
            disabledWithPasswordHtml,
            AuthWebApplicationFactory.DemoPassword,
            disabledWithPasswordFactory.ProfileCatalog.Profiles);

        await using var inconsistentFactory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: "Development");
        using var inconsistentClient = inconsistentFactory.CreateHttpsClient();
        inconsistentFactory.MakeDemoModeInconsistent();
        var inconsistentHtml = await inconsistentClient.GetStringAsync("/Account/Login");
        AssertNoDemoMaterial(
            inconsistentHtml,
            AuthWebApplicationFactory.DemoPassword,
            inconsistentFactory.ProfileCatalog.Profiles);
    }

    [Fact]
    public void Demo_mode_invalid_startup_configuration_remains_fail_closed()
    {
        using var malformedFactory = new AuthWebApplicationFactory(
            demoModeValue: "invalid",
            useMutableDemoOptions: false);
        Assert.Throws<OptionsValidationException>(() => malformedFactory.CreateHttpsClient());

        using var invalidPasswordFactory = new AuthWebApplicationFactory(
            demoMode: true,
            demoPassword: "invalid",
            useMutableDemoOptions: false);
        Assert.Throws<OptionsValidationException>(() => invalidPasswordFactory.CreateHttpsClient());
    }

    [Fact]
    public async Task Published_demo_verification_page_retains_its_disclosure_without_selector_or_prefill()
    {
        await using var factory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: "Development");
        using var client = factory.CreateHttpsClient();

        var html = await client.GetStringAsync("/Account/Verify?returnUrl=%2F");
        Assert.True(html.Contains("Published demo uses sample data only.", StringComparison.Ordinal),
            "Published demo disclosure should remain visible on verification.");
        Assert.False(html.Contains("demo-profile", StringComparison.Ordinal),
            "Verification must not render demo selector markup or script.");
        AssertDemoPasswordOmitted(html);
    }

    [Fact]
    public async Task Published_demo_seeds_fixed_profiles_uses_pkce_and_fails_closed_after_disable()
    {
        await using var factory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: "Development");
        using var client = factory.CreateHttpsClient();
        await factory.SeedDemoAsync();
        await factory.SeedDemoAsync();

        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<AuthDbContext>().Users.ToList();
            Assert.Equal(factory.ProfileCatalog.Profiles.Count,
                users.Count(user => factory.ProfileCatalog.IsPublishedDemoUser(user.Id)));
            Assert.Equal(factory.ProfileCatalog.Manifest.Memberships.Count, scope.ServiceProvider.GetRequiredService<MembershipsDbContext>()
                .Memberships.Count(membership =>
                    factory.ProfileCatalog.Profiles.Select(profile => profile.UserId).Contains(membership.UserId)));
            Assert.Equal(4, scope.ServiceProvider.GetRequiredService<TasksDbContext>().TaskItems.Count());
            Assert.Equal(factory.ProfileCatalog.Manifest.Subscriptions.Single().Id,
                Assert.Single(scope.ServiceProvider.GetRequiredService<BillingDbContext>().TenantSubscriptions).Id);

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AuthUserEntity>>();
            foreach (var profile in factory.ProfileCatalog.Profiles)
            {
                var user = Assert.Single(users, candidate => candidate.Id == profile.UserId);
                Assert.Equal(profile.Email, user.Email);
                Assert.Equal(AuthAccountStatus.Active, user.Status);
                Assert.True(user.EmailConfirmed);
                Assert.Equal([profile.PlatformRole], await userManager.GetRolesAsync(user));
            }
        }

        var loginHtml = await client.GetStringAsync("/Account/Login");
        Assert.Contains("Published demo", loginHtml);
        Assert.All(factory.ProfileCatalog.LoginSelectorProfiles, profile => Assert.Contains(profile.Email, loginHtml));
        Assert.Contains("Create an account", loginHtml);
        var demoRegistrationReturnUrl = AuthorizePath(
            new string('g', 64),
            "demo-registration-gateway");
        var demoRegistrationPage = await client.GetAsync(QueryHelpers.AddQueryString(
            "/Account/Register",
            "returnUrl",
            demoRegistrationReturnUrl));
        var demoRegistrationHtml = await demoRegistrationPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, demoRegistrationPage.StatusCode);
        Assert.Equal(demoRegistrationReturnUrl, HiddenValue(demoRegistrationHtml, "ReturnUrl"));
        AssertDemoPasswordOmitted(demoRegistrationHtml);
        AssertEmptyInput(demoRegistrationHtml, "Input_Password");
        AssertEmptyInput(demoRegistrationHtml, "Input_ConfirmPassword");
        using (var debugRequest = new HttpRequestMessage(HttpMethod.Get, "/api/me"))
        {
            debugRequest.Headers.Add("X-Debug-User-Id", "arbitrary-browser-user");
            debugRequest.Headers.Add("X-Debug-Platform-Role", "Admin");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(debugRequest)).StatusCode);
        }

        var verifier = new string('p', 64);
        var login = await OpenLoginAsync(
            client,
            AuthorizePath(verifier, "demo-enabled", scope: "openid profile email offline_access"));
        var registrationPost = await PostRegistrationAsync(
            client,
            demoRegistrationHtml,
            "disposable-demo@example.com");
        Assert.Equal(HttpStatusCode.Redirect, registrationPost.StatusCode);
        var registrationLocation = new Uri(
            new Uri("https://localhost"),
            Assert.IsType<Uri>(registrationPost.Headers.Location));
        Assert.Equal("/Account/Verify", registrationLocation.AbsolutePath);
        Assert.Equal(demoRegistrationReturnUrl, Assert.Single(
            QueryHelpers.ParseQuery(registrationLocation.Query)["returnUrl"]));
        using (var registrationScope = factory.Services.CreateScope())
        {
            var users = registrationScope.ServiceProvider.GetRequiredService<AuthDbContext>().Users.ToList();
            Assert.Equal(factory.ProfileCatalog.Profiles.Count,
                users.Count(user => factory.ProfileCatalog.IsPublishedDemoUser(user.Id)));
            var disposable = Assert.Single(users, user => user.Email == "disposable-demo@example.com");
            Assert.Equal(AuthAccountStatus.Pending, disposable.Status);
            Assert.False(disposable.EmailConfirmed);
        }

        var userProfile = factory.ProfileCatalog.LoginSelectorProfiles[0];
        var signedIn = await PostLoginAsync(client, login, userProfile.Email, AuthWebApplicationFactory.DemoPassword);
        var authorization = await client.GetAsync(signedIn.Headers.Location);
        var code = Assert.Single(QueryHelpers.ParseQuery(authorization.Headers.Location!.Query)["code"]);
        var tokens = await ExchangeCodeAsync(client, code!, verifier);
        Assert.Equal(HttpStatusCode.OK, tokens.StatusCode);
        using var tokenJson = JsonDocument.Parse(await tokens.Content.ReadAsStringAsync());
        var accessToken = tokenJson.RootElement.GetProperty("access_token").GetString()!;
        var refreshToken = tokenJson.RootElement.GetProperty("refresh_token").GetString()!;

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        meRequest.Headers.Authorization = new("Bearer", accessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(meRequest)).StatusCode);

        factory.DisableDemoMode();
        var cookieRejected = await client.GetAsync(AuthorizePath(new string('q', 64), "demo-disabled"));
        Assert.Equal("/Account/Login", cookieRejected.Headers.Location?.AbsolutePath);
        using var rejectedMeRequest = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        rejectedMeRequest.Headers.Authorization = new("Bearer", accessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(rejectedMeRequest)).StatusCode);
        var rejectedRefresh = await client.PostAsync(
            "/connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = "saas-web",
                ["refresh_token"] = refreshToken
            }));
        Assert.Equal(HttpStatusCode.BadRequest, rejectedRefresh.StatusCode);
        Assert.Equal("invalid_grant",
            (await rejectedRefresh.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
        Assert.DoesNotContain("Published demo", await client.GetStringAsync("/Account/Login"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Account/Register")).StatusCode);
    }

    [Fact]
    public async Task Published_demo_registration_keeps_the_registration_rate_limit()
    {
        await using var factory = new AuthWebApplicationFactory(
            demoMode: true,
            environmentName: "Development");
        using var client = factory.CreateHttpsClient();
        await factory.SeedDemoAsync();

        for (var request = 0; request < 10; request++)
        {
            Assert.Equal(
                HttpStatusCode.OK,
                (await client.GetAsync("/Account/Register")).StatusCode);
        }

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            (await client.PostAsync(
                "/Account/Register",
                new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode);
    }

    [Fact]
    public async Task Published_demo_subscription_seed_is_disabled_by_default()
    {
        await using var factory = new AuthWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        await factory.SeedDemoAsync();
        using var scope = factory.Services.CreateScope();
        Assert.Empty(scope.ServiceProvider.GetRequiredService<BillingDbContext>().TenantSubscriptions);
    }

    [Fact]
    public async Task Demo_mode_is_disabled_by_default_and_debug_headers_do_not_authenticate_outside_development()
    {
        await using var factory = new AuthWebApplicationFactory();
        Assert.Equal(3, factory.ProfileCatalog.LoginSelectorProfiles.Count);
        Assert.Equal(3, factory.ProfileCatalog.LoginSelectorProfiles.Select(profile => profile.UserId).Distinct().Count());
        Assert.False(DemoModeOptions.HasValidPassword("weak"));
        Assert.True(DemoModeOptions.HasValidPassword(AuthWebApplicationFactory.DemoPassword));

        using var client = factory.CreateHttpsClient();
        var profile = factory.ProfileCatalog.LoginSelectorProfiles[0];
        await factory.SeedAsync(CreateUser(
            profile.Email,
            AuthAccountStatus.Active,
            confirmed: true,
            id: profile.UserId));
        await AssertGenericLoginFailureAsync(client, profile.Email, Password);

        using var debugRequest = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        debugRequest.Headers.Add("X-Debug-User-Id", "dev-user-001");
        debugRequest.Headers.Add("X-Debug-Platform-Role", "Admin");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(debugRequest)).StatusCode);
    }

    [Fact]
    public async Task Development_debug_identity_remains_available_without_an_auth_account_row()
    {
        await using var factory = new AuthWebApplicationFactory(environmentName: "Development");
        using var client = factory.CreateHttpsClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Add("X-Debug-User-Id", "dev-user-001");
        request.Headers.Add("X-Debug-Platform-Role", "Admin");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("dev-user-001", profile.GetProperty("userId").GetString());
        Assert.Equal("Development user", profile.GetProperty("accountDisplayName").GetString());
        Assert.Equal("Admin", profile.GetProperty("actor").GetProperty("platformRole").GetString());
        Assert.False(profile.GetProperty("isAssisted").GetBoolean());
    }

    [Fact]
    public async Task Browser_flow_issues_cookie_code_and_tokens_only_for_a_valid_pkce_verifier()
    {
        await using var factory = new AuthWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync(CreateUser("active@example.com", AuthAccountStatus.Active, confirmed: true));
        var verifier = new string('a', 64);
        var state = "state-valid";
        var login = await OpenLoginAsync(client, AuthorizePath(verifier, state));
        var loginResponse = await PostLoginAsync(client, login, "active@example.com", Password);

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Equal(login.ReturnUrl, loginResponse.Headers.Location?.OriginalString);
        Assert.Contains(loginResponse.Headers.GetValues("Set-Cookie"), value =>
            value.StartsWith("__Host-saas-auth=", StringComparison.Ordinal));
        var authorizationResponse = await client.GetAsync(loginResponse.Headers.Location);
        Assert.Equal(HttpStatusCode.Redirect, authorizationResponse.StatusCode);
        var callback = authorizationResponse.Headers.Location!;
        var callbackQuery = QueryHelpers.ParseQuery(callback.Query);
        Assert.Equal(state, callbackQuery["state"]);
        var code = Assert.Single(callbackQuery["code"]);

        var tokenResponse = await ExchangeCodeAsync(client, code!, verifier);
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
        string idToken;
        using (var tokenJson = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync()))
        {
            Assert.False(string.IsNullOrWhiteSpace(tokenJson.RootElement.GetProperty("access_token").GetString()));
            idToken = tokenJson.RootElement.GetProperty("id_token").GetString()!;
        }
        using var idTokenPayload = JsonDocument.Parse(WebEncoders.Base64UrlDecode(idToken.Split('.')[1]));
        Assert.True(idTokenPayload.RootElement.TryGetProperty("auth_time", out _));
        var rejectedVerifier = new string('b', 64);
        var rejectedAuthorization = await client.GetAsync(AuthorizePath(rejectedVerifier, "state-rejected"));
        var rejectedCode = Assert.Single(QueryHelpers.ParseQuery(rejectedAuthorization.Headers.Location!.Query)["code"]);
        var rejectedToken = await ExchangeCodeAsync(client, rejectedCode!, new string('c', 64));
        Assert.Equal(HttpStatusCode.BadRequest, rejectedToken.StatusCode);
        Assert.Equal("invalid_grant", (await rejectedToken.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
        var forcedLogout = await client.GetAsync("/connect/logout");
        Assert.Equal(HttpStatusCode.BadRequest, forcedLogout.StatusCode);
        var logout = await client.GetAsync(QueryHelpers.AddQueryString("/connect/logout", new Dictionary<string, string?> { ["client_id"] = "saas-web", ["id_token_hint"] = idToken, ["post_logout_redirect_uri"] = "https://client.example/" }));
        Assert.Contains(logout.Headers.GetValues("Set-Cookie"), value =>
            value.StartsWith("__Host-saas-auth=;", StringComparison.Ordinal));
        var afterLogout = await client.GetAsync(AuthorizePath(new string('e', 64), "state-after-logout"));
        Assert.Equal("/Account/Login", afterLogout.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Prompt_and_max_age_requirements_follow_oidc_interaction_semantics()
    {
        await using var factory = new AuthWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync(CreateUser("active@example.com", AuthAccountStatus.Active, confirmed: true));

        var silent = await client.GetAsync(AuthorizePath(new string('f', 64), "state-silent", prompt: "none"));
        var silentQuery = QueryHelpers.ParseQuery(silent.Headers.Location!.Query);
        Assert.Equal("login_required", silentQuery["error"]);
        Assert.Equal("state-silent", silentQuery["state"]);
        var initialLogin = await OpenLoginAsync(client, AuthorizePath(new string('g', 64), "state-initial"));
        var signedIn = await PostLoginAsync(client, initialLogin, "active@example.com", Password);
        await client.GetAsync(signedIn.Headers.Location);

        var forced = await OpenLoginAsync(
            client, AuthorizePath(new string('h', 64), "state-forced", prompt: "login", maxAge: "0"));
        Assert.DoesNotContain("prompt=login", forced.ReturnUrl, StringComparison.Ordinal);
        Assert.DoesNotContain("max_age", forced.ReturnUrl, StringComparison.Ordinal);
        var resumed = await PostLoginAsync(client, forced, "active@example.com", Password);
        var codeResponse = await client.GetAsync(resumed.Headers.Location);
        Assert.True(QueryHelpers.ParseQuery(codeResponse.Headers.Location!.Query).ContainsKey("code"));
    }

    [Fact]
    public async Task Login_failures_are_generic_and_never_issue_a_cookie_or_code()
    {
        await using var factory = new AuthWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync(
            CreateUser("active@example.com", AuthAccountStatus.Active, confirmed: true),
            CreateUser("pending@example.com", AuthAccountStatus.Pending, confirmed: false),
            CreateUser("disabled@example.com", AuthAccountStatus.Disabled, confirmed: true));

        await AssertGenericLoginFailureAsync(client, "missing@example.com", Password);
        await AssertGenericLoginFailureAsync(client, "active@example.com", "Wrong-Password-9!");
        await AssertGenericLoginFailureAsync(client, "pending@example.com", Password);
        await AssertGenericLoginFailureAsync(client, "disabled@example.com", Password);

        for (var attempt = 0; attempt < 4; attempt++)
        {
            await AssertGenericLoginFailureAsync(client, "active@example.com", "Wrong-Password-9!");
        }

        await AssertGenericLoginFailureAsync(client, "active@example.com", Password);
    }

    [Fact]
    public async Task Login_attempts_persist_only_bounded_safe_audit_fields_and_are_append_only()
    {
        await using var factory = new AuthWebApplicationFactory();
        var accepted = CreateUser("accepted@example.com", AuthAccountStatus.Active, confirmed: true);
        var wrong = CreateUser("wrong@example.com", AuthAccountStatus.Active, confirmed: true);
        var pending = CreateUser("pending-audit@example.com", AuthAccountStatus.Pending, confirmed: false);
        var disabled = CreateUser("disabled-audit@example.com", AuthAccountStatus.Disabled, confirmed: true);
        var locked = CreateUser("locked@example.com", AuthAccountStatus.Active, confirmed: true);
        locked.LockoutEnabled = true;
        locked.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(30);
        await factory.SeedAsync(accepted, wrong, pending, disabled, locked);

        async Task<HttpResponseMessage> Attempt(string email, string password, string correlation)
        {
            using var attemptClient = factory.CreateHttpsClient();
            var form = await OpenLoginAsync(attemptClient, AuthorizePath(new string('j', 64), correlation));
            return await PostLoginAsync(attemptClient, form, email, password, correlation);
        }

        Assert.Equal(HttpStatusCode.Redirect, (await Attempt(accepted.Email!, Password, "audit-accepted")).StatusCode);
        await AssertGenericLoginResponseAsync(await Attempt("missing@example.com", Password, "audit-missing"));
        await AssertGenericLoginResponseAsync(await Attempt(wrong.Email!, "Wrong-Password-9!", "audit-wrong"));
        await AssertGenericLoginResponseAsync(await Attempt(pending.Email!, Password, "audit-pending"));
        await AssertGenericLoginResponseAsync(await Attempt(disabled.Email!, Password, "audit-disabled"));
        await AssertGenericLoginResponseAsync(await Attempt(locked.Email!, Password, "audit-locked"));

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
        var events = await context.AuditEvents.AsNoTracking().OrderBy(item => item.OccurredAtUtc).ToListAsync();
        Assert.Equal(6, events.Count);
        Assert.All(events, item =>
        {
            Assert.Equal(AuditActions.Login, item.Action);
            Assert.Null(item.TenantId);
            Assert.Equal(TimeSpan.Zero, item.OccurredAtUtc.Offset);
        });
        var succeeded = Assert.Single(events, item => item.CorrelationId == "audit-accepted");
        Assert.Equal(nameof(AuditOutcome.Succeeded), succeeded.Outcome);
        Assert.Equal(accepted.Id, succeeded.ActorUserId);
        Assert.Equal(accepted.Id, succeeded.TargetUserId);
        var missing = Assert.Single(events, item => item.CorrelationId == "audit-missing");
        Assert.Null(missing.ActorUserId);
        Assert.Null(missing.TargetUserId);
        Assert.All(events.Where(item => item != succeeded), item => Assert.Equal(nameof(AuditOutcome.Denied), item.Outcome));
        Assert.Equal(wrong.Id, Assert.Single(events, item => item.CorrelationId == "audit-wrong").TargetUserId);
        Assert.Equal(pending.Id, Assert.Single(events, item => item.CorrelationId == "audit-pending").TargetUserId);
        Assert.Equal(disabled.Id, Assert.Single(events, item => item.CorrelationId == "audit-disabled").TargetUserId);
        Assert.Equal(locked.Id, Assert.Single(events, item => item.CorrelationId == "audit-locked").TargetUserId);
        var serialized = JsonSerializer.Serialize(events);
        Assert.DoesNotContain("example.com", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Password, serialized, StringComparison.Ordinal);

        var metadata = context.Model.FindEntityType(typeof(AuditEventEntity))!;
        Assert.Equal(128, metadata.FindProperty(nameof(AuditEventEntity.ActorUserId))!.GetMaxLength());
        Assert.Equal(128, metadata.FindProperty(nameof(AuditEventEntity.TargetUserId))!.GetMaxLength());
        Assert.Equal(100, metadata.FindProperty(nameof(AuditEventEntity.Action))!.GetMaxLength());
        Assert.Equal(32, metadata.FindProperty(nameof(AuditEventEntity.Outcome))!.GetMaxLength());
        Assert.Equal(128, metadata.FindProperty(nameof(AuditEventEntity.CorrelationId))!.GetMaxLength());
        Assert.Throws<ArgumentException>(() => new AuditEvent(Guid.NewGuid(), null, null, null,
            "auth.login.password=" + Password, AuditOutcome.Succeeded, "invalid-action", DateTimeOffset.UtcNow).Validate());
        Assert.Throws<ArgumentException>(() => new AuditEvent(Guid.NewGuid(), null, null, null,
            AuditActions.Login, (AuditOutcome)999, "invalid-outcome", DateTimeOffset.UtcNow).Validate());
        Assert.Throws<ArgumentException>(() => new AuditEvent(Guid.NewGuid(), "unsafe\nactor", null, null,
            AuditActions.Login, AuditOutcome.Denied, "invalid-actor", DateTimeOffset.UtcNow).Validate());

        var update = await context.AuditEvents.FirstAsync();
        update.Action = "changed";
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
        context.ChangeTracker.Clear();
        context.AuditEvents.Remove(await context.AuditEvents.FirstAsync());
        Assert.Throws<InvalidOperationException>(() => context.SaveChanges());
    }

    [Fact]
    public async Task Audit_write_failure_rejects_valid_login_before_cookie_or_code()
    {
        await using var factory = new AuthWebApplicationFactory(failAuditWrites: true);
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync(CreateUser("audit-failure@example.com", AuthAccountStatus.Active, confirmed: true));
        var form = await OpenLoginAsync(client, AuthorizePath(new string('k', 64), "audit-write-failed"));
        var response = await PostLoginAsync(client, form, "audit-failure@example.com", Password, "audit-write-failed");

        await AssertGenericLoginResponseAsync(response);
        Assert.DoesNotContain(response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            value => value.StartsWith("__Host-saas-auth=", StringComparison.Ordinal));
        var retry = await client.GetAsync(AuthorizePath(new string('l', 64), "audit-no-session"));
        Assert.Equal("/Account/Login", retry.Headers.Location?.AbsolutePath);
        Assert.DoesNotContain("code=", retry.Headers.Location?.OriginalString ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains(factory.Logs.Messages, message =>
            message.Contains("audit-write-failed", StringComparison.Ordinal) &&
            !message.Contains("audit-failure@example.com", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Registration_is_antiforgery_protected_local_only_and_queues_one_delivery()
    {
        await using var factory = new AuthWebApplicationFactory(blockDelivery: true);
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync();

        var registerUrl = QueryHelpers.AddQueryString("/Account/Register", "returnUrl", "//evil.example/path");
        var registerPage = await client.GetAsync(registerUrl);
        var registerHtml = await registerPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, registerPage.StatusCode);
        Assert.Equal("/", HiddenValue(registerHtml, "ReturnUrl"));

        var missingToken = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string> { ["ReturnUrl"] = "/", ["Input.DisplayName"] = "Rejected Person", ["Input.Email"] = "rejected@example.com", ["Input.Password"] = Password, ["Input.ConfirmPassword"] = Password }));
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);

        var registration = await PostRegistrationAsync(client, registerHtml, "new@example.com");
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);
        Assert.Equal("/Account/Verify", registration.Headers.Location?.OriginalString);
        factory.ReleaseDeliveries();
        await factory.WaitForMessageCountAsync(1);
        Assert.DoesNotContain(registration.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            value => value.StartsWith("__Host-saas-auth=", StringComparison.Ordinal));
        var verify = await client.GetAsync(registration.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        Assert.Contains("Email verification is required", await verify.Content.ReadAsStringAsync());

        using (var scope = factory.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<AuthUserEntity>>();
            var user = await manager.FindByEmailAsync("new@example.com");
            Assert.NotNull(user);
            Assert.Equal(AuthAccountStatus.Pending, user.Status);
            Assert.False(user.EmailConfirmed);
            Assert.True(user.VerificationEmailNextRequestAtUtc > DateTimeOffset.UtcNow);
            Assert.Single(scope.ServiceProvider.GetRequiredService<AuthDbContext>()
                .VerificationEmailDeliveries);
        }

        var duplicatePage = await client.GetStringAsync("/Account/Register");
        var duplicate = await PostRegistrationAsync(client, duplicatePage, "new@example.com");
        Assert.Equal(HttpStatusCode.Redirect, duplicate.StatusCode);
        Assert.Equal("/Account/Verify", duplicate.Headers.Location?.OriginalString);
        await Task.Delay(300);
        Assert.Single(factory.EmailSender.Messages);
    }

    [Fact]
    public async Task Registration_handoff_preserves_the_local_authorization_request_into_sign_in()
    {
        await using var factory = new AuthWebApplicationFactory(blockDelivery: true);
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync();
        var authorizePath = AuthorizePath(new string('r', 64), "registration-continuation");

        var registerPage = await client.GetAsync(
            QueryHelpers.AddQueryString("/Account/Register", "returnUrl", authorizePath));
        var registerHtml = await registerPage.Content.ReadAsStringAsync();
        Assert.Equal(authorizePath, HiddenValue(registerHtml, "ReturnUrl"));

        var signInLinks = Regex.Matches(registerHtml, "<a\\b[^>]*href=\"(?<href>[^\"]+)\"[^>]*>Sign in</a>");
        Assert.Equal(2, signInLinks.Count);
        foreach (Match link in signInLinks)
        {
            var location = new Uri(client.BaseAddress!, WebUtility.HtmlDecode(link.Groups["href"].Value));
            Assert.Equal("/Account/Login", location.AbsolutePath);
            Assert.Equal(authorizePath, Assert.Single(QueryHelpers.ParseQuery(location.Query)["returnUrl"]));
            var signInHtml = await client.GetStringAsync(location);
            Assert.Contains("autocomplete=\"current-password\"", signInHtml);
            Assert.Equal(authorizePath, HiddenValue(signInHtml, "ReturnUrl"));
        }

        var registration = await PostRegistrationAsync(client, registerHtml, "continuation@example.com");
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);
        var verifyHeader = Assert.IsType<Uri>(registration.Headers.Location);
        var verifyLocation = new Uri(new Uri("https://localhost"), verifyHeader);
        Assert.Equal("/Account/Verify", verifyLocation.AbsolutePath);
        Assert.Equal(authorizePath, Assert.Single(
            QueryHelpers.ParseQuery(verifyLocation.Query)["returnUrl"]));

        var verifyHtml = await client.GetStringAsync(verifyHeader);
        var hrefMatch = Regex.Match(verifyHtml, "href=\"(?<href>/Account/Login\\?returnUrl=[^\"]+)\"[^>]*>Return to sign in");
        Assert.True(hrefMatch.Success, "The verification page did not preserve the sign-in continuation.");
        var loginHtml = await client.GetStringAsync(WebUtility.HtmlDecode(hrefMatch.Groups["href"].Value));
        Assert.Equal(authorizePath, HiddenValue(loginHtml, "ReturnUrl"));
    }

    [Fact]
    public async Task Email_verification_requires_post_activates_once_and_keeps_sensitive_values_out_of_logs()
    {
        await using var factory = new AuthWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync();
        var registerHtml = await client.GetStringAsync("/Account/Register");
        var registration = await PostRegistrationAsync(client, registerHtml, "verify@example.com");
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);
        var message = Assert.Single(await factory.WaitForMessageCountAsync(1));
        var verificationLink = VerificationLink(message);
        var query = QueryHelpers.ParseQuery(verificationLink.Query);
        var encodedToken = Assert.Single(query["code"])!;
        var rawToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encodedToken));
        Assert.Equal("https", verificationLink.Scheme);
        Assert.Equal("localhost", verificationLink.Host);
        Assert.Equal("/Account/VerifyEmail", verificationLink.AbsolutePath);
        Assert.Equal("verify@example.com", message.Recipient);
        var form = await OpenVerificationAsync(client, verificationLink);
        await AssertUserStateAsync(factory, "verify@example.com", AuthAccountStatus.Pending, false);

        var missingAntiforgery = await client.PostAsync(
            "/Account/VerifyEmail",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["UserId"] = form.UserId,
                ["Code"] = form.Code
            }));
        Assert.Equal(HttpStatusCode.BadRequest, missingAntiforgery.StatusCode);
        var tamperedPrefix = form.Code[0] == 'A' ? 'B' : 'A';
        var tampered = form with { Code = $"{tamperedPrefix}{form.Code[1..]}" };
        var tamperedHtml = await (await PostVerificationAsync(client, tampered)).Content.ReadAsStringAsync();
        var missingUser = form with { UserId = "missing-user" };
        var missingUserHtml = await (await PostVerificationAsync(client, missingUser)).Content.ReadAsStringAsync();
        Assert.Equal(tamperedHtml, missingUserHtml);
        Assert.Contains("class=\"account-notice account-notice--danger\" role=\"alert\"", tamperedHtml);
        var verified = await PostVerificationAsync(client, form);
        var verifiedHtml = await verified.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        Assert.Contains("Your email is verified", verifiedHtml);
        Assert.Contains("class=\"account-notice account-notice--success\" role=\"status\"", verifiedHtml);
        await AssertReturnToSignInAsync(client, verifiedHtml);
        Assert.DoesNotContain(encodedToken, verifiedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(verified.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            value => value.StartsWith("__Host-saas-auth=", StringComparison.Ordinal));
        await AssertUserStateAsync(factory, "verify@example.com", AuthAccountStatus.Active, true);
        var replay = await PostVerificationAsync(client, form);
        var replayHtml = await replay.Content.ReadAsStringAsync();
        Assert.Contains("This verification link could not be used", replayHtml);
        Assert.Equal(replayHtml, tamperedHtml);
        foreach (var secret in new[] { "verify@example.com", Password, verificationLink.AbsoluteUri,
                     encodedToken, rawToken, message.PlainTextBody!, message.HtmlBody! })
        {
            Assert.DoesNotContain(factory.Logs.Messages, entry =>
                entry.Contains(secret, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task Expired_email_verification_fails_generically_and_leaves_the_account_pending()
    {
        await using var factory = new AuthWebApplicationFactory(
            tokenLifespan: TimeSpan.FromTicks(-1));
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync();
        var registerHtml = await client.GetStringAsync("/Account/Register");
        await PostRegistrationAsync(client, registerHtml, "expired@example.com");
        var form = await OpenVerificationAsync(
            client,
            VerificationLink(Assert.Single(await factory.WaitForMessageCountAsync(1))));
        var response = await PostVerificationAsync(client, form);
        Assert.Contains(
            "This verification link could not be used",
            await response.Content.ReadAsStringAsync());
        await AssertUserStateAsync(factory, "expired@example.com", AuthAccountStatus.Pending, false);
    }

    [Fact]
    public async Task Failed_delivery_retries_in_the_background_without_resend_amplification()
    {
        await using var factory = new AuthWebApplicationFactory(EmailDeliveryStatus.Failed);
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync();
        var registerHtml = await client.GetStringAsync("/Account/Register");
        var response = await PostRegistrationAsync(client, registerHtml, "retry@example.com");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Verify", response.Headers.Location?.OriginalString);
        await factory.WaitForMessageCountAsync(1);
        factory.EmailSender.DeliveryStatus = EmailDeliveryStatus.Sent;
        await factory.WaitForMessageCountAsync(2, TimeSpan.FromSeconds(4));
        var wrongPasswordHtml = await client.GetStringAsync("/Account/Register");
        var wrongPasswordRetry = await PostRegistrationAsync(
            client,
            wrongPasswordHtml,
            "retry@example.com",
            "Different-Horse-9!");
        Assert.Equal(HttpStatusCode.Redirect, wrongPasswordRetry.StatusCode);
        Assert.Equal("/Account/Verify", wrongPasswordRetry.Headers.Location?.OriginalString);
        await Task.Delay(300);
        Assert.Equal(2, factory.EmailSender.Messages.Count);
        using var retryScope = factory.Services.CreateScope();
        var retriedUser = await retryScope.ServiceProvider
            .GetRequiredService<UserManager<AuthUserEntity>>()
            .FindByEmailAsync("retry@example.com");
        Assert.NotNull(retriedUser);
        Assert.Equal(AuthAccountStatus.Pending, retriedUser.Status);
        var delivery = Assert.Single(retryScope.ServiceProvider
            .GetRequiredService<AuthDbContext>().VerificationEmailDeliveries);
        Assert.Equal("Sent", delivery.CompletionStatus);
        Assert.Equal(2, delivery.AttemptCount);
    }

    [Fact]
    public async Task Password_recovery_is_neutral_bounded_and_delivers_without_sensitive_logs()
    {
        await using var factory = new AuthWebApplicationFactory();
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync(CreateUser("recover@example.com", AuthAccountStatus.Active, true));
        var page = await client.GetAsync("/Account/ForgotPassword");
        var pageHtml = await page.Content.ReadAsStringAsync();
        var antiforgery = HiddenValue(pageHtml, "__RequestVerificationToken");
        Assert.Contains("no-store", page.Headers.CacheControl?.ToString());
        Assert.Equal("no-referrer", Assert.Single(page.Headers.GetValues("Referrer-Policy")));
        var missingToken = await client.PostAsync("/Account/ForgotPassword",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["Input.Email"] = "recover@example.com" }));
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);

        var known = await PostRecoveryAsync(client, antiforgery, "recover@example.com");
        var unknown = await PostRecoveryAsync(client, antiforgery, "missing@example.com");
        Assert.Equal(await known.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
        Assert.Contains("class=\"account-notice account-notice--success\" role=\"status\"",
            await known.Content.ReadAsStringAsync());
        await PostRecoveryAsync(client, antiforgery, "recover@example.com");
        Assert.Contains("maximum length", await (await PostRecoveryAsync(
            client, antiforgery, $"{new string('a', 310)}@example.com")).Content.ReadAsStringAsync());
        var message = Assert.Single(await factory.WaitForMessageCountAsync(1));
        var link = MessageLink(message);
        Assert.Equal("/Account/ResetPassword", link.AbsolutePath);
        Assert.Equal("recover@example.com", message.Recipient);
        await Task.Delay(200);
        Assert.Single(factory.EmailSender.Messages);

        var queue = new PasswordResetEmailDeliveryQueue(1);
        var now = DateTimeOffset.UtcNow;
        Assert.True(queue.TryEnqueue("one", true, now));
        Assert.False(queue.TryEnqueue("one", true, now));
        Assert.False(queue.TryEnqueue("two", true, now));
        foreach (var secret in new[] { "recover@example.com", link.AbsoluteUri, message.HtmlBody! })
            Assert.DoesNotContain(factory.Logs.Messages, entry => entry.Contains(secret, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Password_recovery_rate_limit_and_delivery_retry_are_bounded()
    {
        await using var rateFactory = new AuthWebApplicationFactory();
        using var rateClient = rateFactory.CreateHttpsClient();
        await rateFactory.SeedAsync();
        var html = await rateClient.GetStringAsync("/Account/ForgotPassword");
        var token = HiddenValue(html, "__RequestVerificationToken");
        for (var attempt = 0; attempt < 5; attempt++)
            Assert.Equal(HttpStatusCode.OK,
                (await PostRecoveryAsync(rateClient, token, "missing@example.com")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await PostRecoveryAsync(rateClient, token, "missing@example.com")).StatusCode);

        await using var retryFactory = new AuthWebApplicationFactory(EmailDeliveryStatus.Failed);
        using var retryClient = retryFactory.CreateHttpsClient();
        await retryFactory.SeedAsync(CreateUser("retry-reset@example.com", AuthAccountStatus.Active, true));
        var retryPage = await retryClient.GetStringAsync("/Account/ForgotPassword");
        await PostRecoveryAsync(retryClient, HiddenValue(retryPage, "__RequestVerificationToken"),
            "retry-reset@example.com");
        await retryFactory.WaitForMessageCountAsync(3, TimeSpan.FromSeconds(5));
        await Task.Delay(2200);
        Assert.Equal(3, retryFactory.EmailSender.Messages.Count);
    }

    [Fact]
    public async Task Password_reset_rejects_tamper_and_replay_then_revokes_sessions_and_changes_login()
    {
        await using var factory = new AuthWebApplicationFactory(immediateStampValidation: true);
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync(CreateUser("reset@example.com", AuthAccountStatus.Active, true));
        var verifier = new string('r', 64);
        var login = await OpenLoginAsync(client,
            AuthorizePath(verifier, "reset-session", scope: "openid profile email offline_access"));
        var signedIn = await PostLoginAsync(client, login, "reset@example.com", Password);
        var authorization = await client.GetAsync(signedIn.Headers.Location);
        var code = Assert.Single(QueryHelpers.ParseQuery(authorization.Headers.Location!.Query)["code"]);
        var tokens = await ExchangeCodeAsync(client, code!, verifier);
        using var tokenJson = JsonDocument.Parse(await tokens.Content.ReadAsStringAsync());
        var refreshToken = tokenJson.RootElement.GetProperty("refresh_token").GetString()!;

        var forgot = await client.GetStringAsync("/Account/ForgotPassword");
        await PostRecoveryAsync(client, HiddenValue(forgot, "__RequestVerificationToken"), "reset@example.com");
        var message = Assert.Single(await factory.WaitForMessageCountAsync(1));
        var resetLink = MessageLink(message);
        var form = await OpenResetAsync(client, resetLink);
        var missingAntiforgery = await client.PostAsync("/Account/ResetPassword",
            ResetContent(form with { AntiforgeryToken = string.Empty }, ReplacementPassword));
        Assert.Equal(HttpStatusCode.BadRequest, missingAntiforgery.StatusCode);
        var tampered = form with { Code = $"{(form.Code[0] == 'A' ? 'B' : 'A')}{form.Code[1..]}" };
        var tamperedHtml = await (await PostResetAsync(client, tampered, ReplacementPassword))
            .Content.ReadAsStringAsync();
        Assert.Contains("could not be used", tamperedHtml);
        Assert.Contains("class=\"account-notice account-notice--danger\" role=\"alert\"", tamperedHtml);
        await AssertReturnToSignInAsync(client, tamperedHtml);
        var weak = await PostResetAsync(client, form, "short");
        Assert.Contains("minimum length", await weak.Content.ReadAsStringAsync());
        var oversized = await PostResetAsync(client, form, new string('A', 257));
        Assert.Contains("maximum length", await oversized.Content.ReadAsStringAsync());

        var reset = await PostResetAsync(client, form, ReplacementPassword);
        var resetHtml = await reset.Content.ReadAsStringAsync();
        Assert.Contains("Your password was reset", resetHtml);
        Assert.Contains("class=\"account-notice account-notice--success\" role=\"status\"", resetHtml);
        await AssertReturnToSignInAsync(client, resetHtml);
        var replayForm = await OpenResetAsync(client, resetLink);
        var replayHtml = await (await PostResetAsync(client, replayForm, ReplacementPassword))
            .Content.ReadAsStringAsync();
        Assert.Equal(tamperedHtml, replayHtml);
        var afterReset = await client.GetAsync(AuthorizePath(new string('s', 64), "after-reset"));
        Assert.Equal("/Account/Login", afterReset.Headers.Location?.AbsolutePath);
        var refresh = await RefreshAsync(client, refreshToken);
        Assert.Equal(HttpStatusCode.BadRequest, refresh.StatusCode);

        using var newClient = factory.CreateHttpsClient();
        await AssertGenericLoginFailureAsync(newClient, "reset@example.com", Password);
        var replacementLogin = await OpenLoginAsync(
            newClient, AuthorizePath(new string('t', 64), "replacement-login"));
        Assert.Equal(HttpStatusCode.Redirect,
            (await PostLoginAsync(newClient, replacementLogin, "reset@example.com", ReplacementPassword)).StatusCode);
        foreach (var secret in new[] { Password, ReplacementPassword, form.Code, refreshToken })
            Assert.DoesNotContain(factory.Logs.Messages, entry => entry.Contains(secret, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Expired_password_reset_token_fails_without_changing_the_password()
    {
        await using var factory = new AuthWebApplicationFactory(tokenLifespan: TimeSpan.FromTicks(-1));
        using var client = factory.CreateHttpsClient();
        await factory.SeedAsync(CreateUser("expired-reset@example.com", AuthAccountStatus.Active, true));
        var forgot = await client.GetStringAsync("/Account/ForgotPassword");
        await PostRecoveryAsync(client, HiddenValue(forgot, "__RequestVerificationToken"),
            "expired-reset@example.com");
        var form = await OpenResetAsync(client, MessageLink(
            Assert.Single(await factory.WaitForMessageCountAsync(1))));
        Assert.Contains("could not be used",
            await (await PostResetAsync(client, form, ReplacementPassword)).Content.ReadAsStringAsync());
        var login = await OpenLoginAsync(client, AuthorizePath(new string('u', 64), "expired-login"));
        Assert.Equal(HttpStatusCode.Redirect,
            (await PostLoginAsync(client, login, "expired-reset@example.com", Password)).StatusCode);
    }

    private static async Task AssertGenericLoginFailureAsync(HttpClient client, string email, string password)
    {
        var verifier = new string('d', 64);
        var login = await OpenLoginAsync(client, AuthorizePath(verifier, Guid.NewGuid().ToString("N")));
        var response = await PostLoginAsync(client, login, email, password);
        await AssertGenericLoginResponseAsync(response);
    }

    private static async Task<string> GetDemoAccessTokenAsync(
        AuthWebApplicationFactory factory,
        HttpClient client,
        string platformRole,
        char verifierCharacter,
        string? userId = null)
    {
        var profile = (userId is null ? factory.ProfileCatalog.LoginSelectorProfiles : factory.ProfileCatalog.Profiles)
            .Single(item => item.PlatformRole == platformRole && (userId is null || item.UserId == userId));
        var verifier = new string(verifierCharacter, 64);
        var login = await OpenLoginAsync(
            client,
            AuthorizePath(verifier, $"assisted-{platformRole.ToLowerInvariant()}-{Guid.NewGuid():N}"));
        var signedIn = await PostLoginAsync(
            client,
            login,
            profile.Email,
            AuthWebApplicationFactory.DemoPassword);
        Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
        var authorization = await client.GetAsync(signedIn.Headers.Location);
        var code = Assert.Single(QueryHelpers.ParseQuery(authorization.Headers.Location!.Query)["code"]);
        var tokens = await ExchangeCodeAsync(client, code!, verifier);
        Assert.Equal(HttpStatusCode.OK, tokens.StatusCode);
        return (await tokens.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("access_token").GetString()!;
    }

    private static async Task<Guid> StartAssistedSessionAsync(
        HttpClient client,
        string accessToken,
        Guid tenantId,
        string targetUserId,
        int durationMinutes)
    {
        using var request = BearerRequest(HttpMethod.Post, "/api/assisted-access/sessions", accessToken);
        request.Content = JsonContent.Create(new
        {
            tenantId,
            targetUserId,
            reason = "Investigate the reported tenant checkout failure",
            durationMinutes
        });
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("sessionId").GetGuid();
    }

    private static HttpRequestMessage BearerRequest(HttpMethod method, string path, string accessToken)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new("Bearer", accessToken);
        return request;
    }

    private static HttpRequestMessage AssistedRequest(
        HttpMethod method,
        string path,
        string accessToken,
        Guid sessionId,
        Guid? tenantId = null)
    {
        var request = BearerRequest(method, path, accessToken);
        request.Headers.Add("X-Assisted-Access-Session", sessionId.ToString("D"));
        if (tenantId.HasValue)
        {
            request.Headers.Add("X-Tenant-Id", tenantId.Value.ToString("D"));
        }
        return request;
    }

    private static async Task<string> AssertGenericLoginResponseAsync(HttpResponseMessage response)
    {
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(GenericLoginError, html);
        Assert.Matches(
            "<div(?=[^>]*class=\\\"validation-summary-errors\\\")(?=[^>]*role=\\\"alert\\\")(?=[^>]*tabindex=\\\"-1\\\")[^>]*>",
            html);
        Assert.DoesNotContain(response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            value => value.StartsWith("__Host-saas-auth=", StringComparison.Ordinal));
        return html;
    }

    private static async Task AssertDemoApiAccessAsync(
        HttpClient client,
        string accessToken,
        string expectedRole,
        string expectedDisplayName)
    {
        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        meRequest.Headers.Authorization = new("Bearer", accessToken);
        using var meResponse = await client.SendAsync(meRequest);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        using var me = JsonDocument.Parse(await meResponse.Content.ReadAsStringAsync());
        Assert.Equal(expectedRole, me.RootElement.GetProperty("platformRole").GetString());
        Assert.Equal(expectedDisplayName, me.RootElement.GetProperty("accountDisplayName").GetString());

        var permissions = me.RootElement.GetProperty("permissions");
        var canReadAcrossTenants = expectedRole is "Support" or "Admin";
        var canWriteAcrossTenants = expectedRole == "Admin";
        Assert.Equal(canReadAcrossTenants,
            permissions.GetProperty("canReadAcrossTenants").GetBoolean());
        Assert.Equal(canWriteAcrossTenants,
            permissions.GetProperty("canWriteAcrossTenants").GetBoolean());
        Assert.Equal(expectedRole == "Admin", permissions.GetProperty("canManageUsers").GetBoolean());
        Assert.Equal(expectedRole == "Admin", permissions.GetProperty("canManageRoles").GetBoolean());

        using var tenantsRequest = new HttpRequestMessage(HttpMethod.Get, "/api/admin/tenants");
        tenantsRequest.Headers.Authorization = new("Bearer", accessToken);
        using var tenantsResponse = await client.SendAsync(tenantsRequest);
        Assert.Equal(expectedRole == "User" ? HttpStatusCode.Forbidden : HttpStatusCode.OK,
            tenantsResponse.StatusCode);
    }

    private static void AssertDemoSelectorMarkup(
        string html,
        IReadOnlyList<PublishedDemoProfile> selectorProfiles)
    {
        Assert.True(html.Contains("account-demo\" aria-label=\"Published demo mode\">",
            StringComparison.Ordinal), "The published demo disclosure was not rendered.");
        Assert.True(html.Contains("for=\"demo-profile\">Demo profile</label>",
            StringComparison.Ordinal), "The selector label was not rendered.");
        Assert.True(html.Contains("id=\"demo-profile-help\"", StringComparison.Ordinal) &&
                    html.Contains("Choose a profile and enter the demo password.", StringComparison.Ordinal),
            "The selector help text was not rendered.");
        Assert.True(html.Contains("<select id=\"demo-profile\" aria-describedby=\"demo-profile-help\">",
            StringComparison.Ordinal), "The native selector was not rendered.");
        Assert.False(html.Contains("name=\"demo-profile\"", StringComparison.Ordinal),
            "The selector must not be posted as an authority-bearing field.");

        var optionMatches = Regex.Matches(html, "<option\\b[^>]*value=\"(?<role>User|Support|Admin)\"[^>]*>",
            RegexOptions.CultureInvariant);
        Assert.True(optionMatches.Count == selectorProfiles.Count,
            "The selector must contain exactly the three fixed profiles.");
        var roles = optionMatches.Select(match => match.Groups["role"].Value).ToArray();
        Assert.True(roles.SequenceEqual(selectorProfiles.Select(profile => profile.PlatformRole)),
            "The selector options must remain in catalog order.");
        Assert.True(SelectedDemoProfile(html) == "User", "User must be the initial demo profile.");
        foreach (var profile in selectorProfiles)
        {
            var label = Regex.Escape($"{profile.DisplayName} ({profile.PlatformRole})");
            var option = Regex.Match(WebUtility.HtmlDecode(html),
                $"<option(?=[^>]*data-email=\"{Regex.Escape(profile.Email)}\")[^>]*>{label}</option>",
                RegexOptions.CultureInvariant);
            Assert.True(option.Success, "A fixed catalog profile was not rendered from server data.");
        }

        Assert.True(html.Contains("profile.addEventListener(\"change\"", StringComparison.Ordinal),
            "The selector must update fields only after an intentional change.");
        var selectorScript = ScriptWithAttribute(html, "data-demo-selector-script");
        Assert.Contains("email.value = selected.dataset.email", selectorScript, StringComparison.Ordinal);
        Assert.DoesNotContain("password", selectorScript, StringComparison.OrdinalIgnoreCase);
        Assert.False(selectorScript.Contains("DOMContentLoaded", StringComparison.Ordinal) ||
                      selectorScript.Contains("submit(", StringComparison.Ordinal) ||
                      selectorScript.Contains("fetch(", StringComparison.Ordinal) ||
                      selectorScript.Contains("window.location", StringComparison.Ordinal) ||
                      selectorScript.Contains("localStorage", StringComparison.Ordinal) ||
                      selectorScript.Contains("sessionStorage", StringComparison.Ordinal) ||
                      selectorScript.Contains("document.cookie", StringComparison.Ordinal) ||
                      selectorScript.Contains("analytics", StringComparison.OrdinalIgnoreCase),
            "The selector script must not initialize, submit, navigate, persist, analyze, or call the network.");
    }

    private static void AssertDemoPasswordOmitted(string html)
    {
        Assert.False(WebUtility.HtmlDecode(html).Contains(AuthWebApplicationFactory.DemoPassword, StringComparison.Ordinal),
            "Public account markup must omit the server-configured demo password.");
        Assert.DoesNotContain("data-password=", html, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertNoDemoMaterial(
        string html,
        string password,
        IReadOnlyList<PublishedDemoProfile> profiles)
    {
        Assert.False(html.Contains("account-demo\" aria-label=\"Published demo mode\"", StringComparison.Ordinal) ||
                     html.Contains("demo-profile", StringComparison.Ordinal) ||
                     html.Contains("data-password=\"", StringComparison.Ordinal) ||
                     html.Contains(password, StringComparison.Ordinal),
            "Non-demo markup must not expose demo UI, data, or credentials.");
        foreach (var profile in profiles)
        {
            Assert.False(html.Contains(profile.Email, StringComparison.Ordinal),
                "Non-demo markup must not expose catalog credentials.");
        }
    }

    private static string InputValue(string html, string id)
    {
        var match = Regex.Match(html,
            $"<input(?=[^>]*id=\"{Regex.Escape(id)}\")(?=[^>]*value=\"(?<value>[^\"]*)\")[^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        Assert.True(match.Success, "The expected credential field value was not rendered.");
        return WebUtility.HtmlDecode(match.Groups["value"].Value);
    }

    private static string ScriptWithAttribute(string html, string attribute)
    {
        var match = Regex.Match(
            html,
            $"<script[^>]*{Regex.Escape(attribute)}[^>]*>(?<script>[\\s\\S]*?)</script>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        Assert.True(match.Success, $"Script '{attribute}' was not rendered.");
        return match.Groups["script"].Value;
    }

    private static bool HasAutofocus(string html, string id) =>
        Regex.IsMatch(html, $"<input(?=[^>]*id=\"{Regex.Escape(id)}\")(?=[^>]*\\bautofocus(?:[=\\s>]))[^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static bool HasInputValidationError(string html, string id) =>
        Regex.IsMatch(html, $"<input(?=[^>]*id=\"{Regex.Escape(id)}\")(?=[^>]*\\binput-validation-error(?:[\\s\"]|$))[^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string? SelectedDemoProfile(string html)
    {
        var match = Regex.Match(html,
            "<option(?=[^>]*\\bselected(?:[=\\s>]))[^>]*value=\"(?<role>User|Support|Admin)\"[^>]*>",
            RegexOptions.CultureInvariant);
        return match.Success ? match.Groups["role"].Value : null;
    }

    private static async Task AssertUserStateAsync(
        AuthWebApplicationFactory factory, string email, AuthAccountStatus status, bool confirmed)
    {
        using var scope = factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<AuthUserEntity>>()
            .FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.Equal(status, user.Status);
        Assert.Equal(confirmed, user.EmailConfirmed);
    }

    private static async Task<LoginForm> OpenLoginAsync(HttpClient client, string authorizePath)
    {
        var challenge = await client.GetAsync(authorizePath);
        Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
        Assert.Equal("/Account/Login", challenge.Headers.Location?.AbsolutePath);

        var page = await client.GetAsync(challenge.Headers.Location);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        return new LoginForm(HiddenValue(html, "__RequestVerificationToken"), HiddenValue(html, "ReturnUrl"), html);
    }

    private static Task<HttpResponseMessage> PostLoginAsync(
        HttpClient client,
        LoginForm form,
        string email,
        string password,
        IReadOnlyDictionary<string, string>? additionalFields = null)
    {
        var fields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = form.AntiforgeryToken,
            ["ReturnUrl"] = form.ReturnUrl,
            ["Input.Email"] = email,
            ["Input.Password"] = password
        };
        if (additionalFields is not null)
        {
            foreach (var field in additionalFields)
                fields[field.Key] = field.Value;
        }

        return client.PostAsync("/Account/Login", new FormUrlEncodedContent(fields));
    }

    private static Task<HttpResponseMessage> PostLoginAsync(
        HttpClient client,
        LoginForm form,
        string email,
        string password,
        string correlationId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/Account/Login")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = form.AntiforgeryToken,
                ["ReturnUrl"] = form.ReturnUrl,
                ["Input.Email"] = email,
                ["Input.Password"] = password
            })
        };
        request.Headers.Add("X-Correlation-ID", correlationId);
        return client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> PostRegistrationAsync(
        HttpClient client,
        string pageHtml,
        string email,
        string password = Password) =>
        client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = HiddenValue(pageHtml, "__RequestVerificationToken"), ["ReturnUrl"] = HiddenValue(pageHtml, "ReturnUrl"), ["Input.DisplayName"] = "New Person", ["Input.Email"] = email, ["Input.Password"] = password, ["Input.ConfirmPassword"] = password }));

    private static Task<HttpResponseMessage> PostRecoveryAsync(
        HttpClient client, string antiforgeryToken, string email) =>
        client.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgeryToken,
                ["Input.Email"] = email
            }));

    private static async Task<ResetForm> OpenResetAsync(HttpClient client, Uri link)
    {
        var response = await client.GetAsync(link);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
        return new ResetForm(
            HiddenValue(html, "__RequestVerificationToken"),
            HiddenValue(html, "UserId"),
            HiddenValue(html, "Code"));
    }

    private static Task<HttpResponseMessage> PostResetAsync(
        HttpClient client, ResetForm form, string password) =>
        client.PostAsync("/Account/ResetPassword", ResetContent(form, password));

    private static FormUrlEncodedContent ResetContent(ResetForm form, string password) =>
        new(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = form.AntiforgeryToken,
            ["UserId"] = form.UserId,
            ["Code"] = form.Code,
            ["Input.Password"] = password,
            ["Input.ConfirmPassword"] = password
        });

    private static async Task<VerificationForm> OpenVerificationAsync(
        HttpClient client,
        Uri verificationLink)
    {
        var response = await client.GetAsync(verificationLink);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Confirm that you want to activate this account.", html);
        return new VerificationForm(
            HiddenValue(html, "__RequestVerificationToken"),
            HiddenValue(html, "UserId"),
            HiddenValue(html, "Code"));
    }

    private static Task<HttpResponseMessage> PostVerificationAsync(
        HttpClient client,
        VerificationForm form) =>
        client.PostAsync("/Account/VerifyEmail", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = form.AntiforgeryToken, ["UserId"] = form.UserId, ["Code"] = form.Code }));

    private static Uri VerificationLink(EmailMessage message)
    {
        var match = Regex.Match(message.PlainTextBody!, @"https://\S+");
        Assert.True(match.Success, "The email did not contain a verification link.");
        return new Uri(match.Value);
    }

    private static Uri MessageLink(EmailMessage message) => VerificationLink(message);

    private static Task<HttpResponseMessage> ExchangeCodeAsync(HttpClient client, string code, string verifier) =>
        client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "authorization_code", ["client_id"] = "saas-web", ["redirect_uri"] = AuthWebApplicationFactory.RedirectUri, ["code"] = code, ["code_verifier"] = verifier }));

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = "saas-web",
                ["refresh_token"] = refreshToken
            }));

    private static string AuthorizePath(
        string verifier,
        string state,
        string? prompt = null,
        string? maxAge = null,
        string scope = "openid profile email")
    {
        var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        return QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?> { ["client_id"] = "saas-web", ["redirect_uri"] = AuthWebApplicationFactory.RedirectUri, ["response_type"] = "code", ["scope"] = scope, ["code_challenge"] = challenge, ["code_challenge_method"] = "S256", ["state"] = state, ["nonce"] = "nonce-value", ["prompt"] = prompt, ["max_age"] = maxAge });
    }

    private static string HiddenValue(string html, string name)
    {
        var match = Regex.Match(
            html,
            $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*value=\"([^\"]*)\"[^>]*>",
            RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"Hidden input '{name}' was not rendered.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static void AssertEmptyInput(string html, string id)
    {
        var input = Regex.Match(
            html,
            $"<input[^>]*id=\"{Regex.Escape(id)}\"[^>]*>",
            RegexOptions.IgnoreCase);
        Assert.True(input.Success, $"Input '{id}' was not rendered.");
        Assert.DoesNotMatch("value=\"[^\"]+\"", input.Value);
    }

    private static async Task AssertReturnToSignInAsync(HttpClient client, string html)
    {
        var match = Regex.Match(
            html,
            "<a[^>]*href=\"(?<href>[^\"]+)\"[^>]*>Return to sign in</a>",
            RegexOptions.IgnoreCase);
        Assert.True(match.Success, "The page did not render a Return to sign in link.");
        var href = WebUtility.HtmlDecode(match.Groups["href"].Value);
        Assert.Equal("/Account/Login", new Uri(new Uri("https://localhost"), href).AbsolutePath);

        var login = await client.GetAsync(href);
        var loginHtml = await login.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Contains("<h1 id=\"page-title\">Welcome back</h1>", loginHtml);
        Assert.Contains("name=\"Input.Email\"", loginHtml);
        Assert.Contains("name=\"Input.Password\"", loginHtml);
    }

    private static void AssertCssContrast(
        string html, string foreground, string background, int scheme, double minimum)
    {
        var ratio = ContrastRatio(CssHex(html, foreground, scheme), CssHex(html, background, scheme));
        Assert.True(ratio >= minimum,
            $"{foreground} on {background} has contrast {ratio:F2}:1; expected at least {minimum:F1}:1.");
    }

    private static string CssHex(string html, string property, int scheme) =>
        Regex.Matches(html, $"{Regex.Escape(property)}:\\s*(#[0-9a-fA-F]{{6}})")
            .Cast<Match>().ElementAt(scheme).Groups[1].Value;

    private static double ContrastRatio(string first, string second)
    {
        var firstLuminance = Luminance(first);
        var secondLuminance = Luminance(second);
        return (Math.Max(firstLuminance, secondLuminance) + .05) /
               (Math.Min(firstLuminance, secondLuminance) + .05);
    }

    private static double Luminance(string hex)
    {
        var channels = new[] { 1, 3, 5 }
            .Select(index => Convert.ToInt32(hex.Substring(index, 2), 16) / 255d)
            .Select(value => value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4))
            .ToArray();
        return .2126 * channels[0] + .7152 * channels[1] + .0722 * channels[2];
    }

    private static AuthUserEntity CreateUser(
        string email,
        AuthAccountStatus status,
        bool confirmed,
        string? id = null) => new()
        {
            Id = id ?? Guid.NewGuid().ToString("N"),
            UserName = email,
            Email = email,
            DisplayName = email.Split('@')[0],
            EmailConfirmed = confirmed,
            Status = status
        };

    private sealed record LoginForm(string AntiforgeryToken, string ReturnUrl, string Html);
    private sealed record VerificationForm(string AntiforgeryToken, string UserId, string Code);
    private sealed record ResetForm(string AntiforgeryToken, string UserId, string Code);
}

public sealed class AuthWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string RedirectUri = "https://client.example/callback";
    public const string DemoPassword = "Published-Demo-9!";
    private const string SeedPassword = "Correct-Horse-9!";
    private readonly string auditDatabaseName = $"audit-pkce-{Guid.NewGuid():N}";
    private readonly string databaseName = $"auth-pkce-{Guid.NewGuid():N}";
    private readonly string tenantsDatabaseName = $"tenants-pkce-{Guid.NewGuid():N}";
    private readonly string membershipsDatabaseName = $"memberships-pkce-{Guid.NewGuid():N}";
    private readonly string tasksDatabaseName = $"tasks-pkce-{Guid.NewGuid():N}";
    private readonly string catalogDatabaseName = $"catalog-pkce-{Guid.NewGuid():N}";
    private readonly string billingDatabaseName = $"billing-pkce-{Guid.NewGuid():N}";
    private readonly TimeSpan? tokenLifespan;
    private readonly bool immediateStampValidation;
    private readonly bool useMutableDemoOptions;
    private readonly MutableDemoModeOptions demoModeOptions;
    private readonly string demoModeValue;
    private readonly string demoPassword;
    private readonly string environmentName;
    private readonly bool failAuditWrites;
    private readonly TestOpenIddictCredentials? openIddictCredentials;
    private readonly TimeProvider? timeProvider;
    private readonly string webClientPostLogoutRedirectUri;
    private readonly string webClientPublicUri;
    private readonly string? localDemoAutofillValue;
    private readonly string issuer;

    public AuthWebApplicationFactory(
        EmailDeliveryStatus deliveryStatus = EmailDeliveryStatus.Sent,
        TimeSpan? tokenLifespan = null,
        bool blockDelivery = false,
        bool demoMode = false,
        string environmentName = "Testing",
        bool failAuditWrites = false,
        bool immediateStampValidation = false,
        string? demoModeValue = null,
        string? demoPassword = null,
        bool useMutableDemoOptions = true,
        string webClientPostLogoutRedirectUri = "https://client.example/",
        string webClientPublicUri = "https://client.example/",
        TimeProvider? timeProvider = null,
        string? localDemoAutofillValue = null,
        string issuer = "https://localhost/")
    {
        EmailSender = new RecordingEmailSender(deliveryStatus, blockDelivery);
        this.tokenLifespan = tokenLifespan;
        this.environmentName = environmentName;
        this.failAuditWrites = failAuditWrites;
        this.immediateStampValidation = immediateStampValidation;
        this.useMutableDemoOptions = useMutableDemoOptions;
        this.demoModeValue = demoModeValue ?? demoMode.ToString();
        this.demoPassword = demoPassword ?? (demoMode ? DemoPassword : string.Empty);
        this.webClientPostLogoutRedirectUri = webClientPostLogoutRedirectUri;
        this.webClientPublicUri = webClientPublicUri;
        this.timeProvider = timeProvider;
        this.localDemoAutofillValue = localDemoAutofillValue;
        this.issuer = issuer;
        openIddictCredentials = environmentName == Environments.Development
            ? null
            : TestOpenIddictCredentials.Create();
        demoModeOptions = new MutableDemoModeOptions(
            bool.TryParse(this.demoModeValue, out var configuredDemoMode) && configuredDemoMode,
            this.demoPassword);
    }

    public RecordingEmailSender EmailSender { get; }
    public RecordingLoggerProvider Logs { get; } = new();
    public IPublishedDemoProfileCatalog ProfileCatalog =>
        Services.GetRequiredService<IPublishedDemoProfileCatalog>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environmentName);
        // Persistence reads its configuration before the test host is built.
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=unused;Database=unused;Username=unused");
        builder.UseSetting(DemoModeOptions.EnabledKey, demoModeValue);
        builder.UseSetting(DemoModeOptions.PasswordKey, demoPassword);
        builder.UseSetting(DemoModeOptions.LocalAutofillKey, localDemoAutofillValue);
        builder.UseSetting("Authentication:Issuer", issuer);
        builder.UseSetting(
            "Authentication:WebClientPostLogoutRedirectUris:0",
            webClientPostLogoutRedirectUri);
        builder.UseSetting("Authentication:WebClientPublicUri", webClientPublicUri);
        if (openIddictCredentials is not null)
        {
            builder.UseSetting("Authentication:SigningCertificate:Path", openIddictCredentials.SigningPath);
            builder.UseSetting("Authentication:SigningCertificate:Password", TestOpenIddictCredentials.Password);
            builder.UseSetting("Authentication:EncryptionCertificate:Path", openIddictCredentials.EncryptionPath);
            builder.UseSetting("Authentication:EncryptionCertificate:Password", TestOpenIddictCredentials.Password);
        }
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var values = new Dictionary<string, string?>
            {
                ["Application:ApplyMigrationsOnStartup"] = "false",
                ["Application:SeedReferenceData"] = "false",
                [DemoModeOptions.EnabledKey] = demoModeValue,
                [DemoModeOptions.PasswordKey] = demoPassword,
                [DemoModeOptions.LocalAutofillKey] = localDemoAutofillValue,
                ["Authentication:Issuer"] = issuer,
                ["Authentication:WebClientId"] = "saas-web",
                ["Authentication:WebClientPublicUri"] = webClientPublicUri,
                ["Authentication:WebClientRedirectUris:0"] = RedirectUri,
                ["Authentication:WebClientPostLogoutRedirectUris:0"] = webClientPostLogoutRedirectUri,
                ["Authentication:VerificationEmailDeliveryPollMilliseconds"] = "100",
                ["Authentication:VerificationEmailDeliveryRetrySeconds"] = "1"
            };
            openIddictCredentials?.Apply(values);
            configuration.AddInMemoryCollection(values);
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IOptions<AuthenticationOptions>>();
            services.AddSingleton<IOptions<AuthenticationOptions>>(Options.Create(new AuthenticationOptions
            {
                Issuer = issuer,
                WebClientId = "saas-web",
                WebClientPublicUri = webClientPublicUri,
                WebClientRedirectUris = [RedirectUri],
                WebClientPostLogoutRedirectUris = [webClientPostLogoutRedirectUri],
                VerificationEmailDeliveryPollMilliseconds = 100,
                VerificationEmailDeliveryRetrySeconds = 1
            }));
            services.RemoveAll<DbContextOptions<AuditDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AuditDbContext>>();
            services.RemoveAll<AuditDbContext>();
            services.RemoveAll<DbContextOptions<AuthDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AuthDbContext>>();
            services.RemoveAll<AuthDbContext>();
            services.RemoveAll<DbContextOptions<TenantsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<TenantsDbContext>>();
            services.RemoveAll<TenantsDbContext>();
            services.RemoveAll<DbContextOptions<MembershipsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<MembershipsDbContext>>();
            services.RemoveAll<MembershipsDbContext>();
            services.RemoveAll<DbContextOptions<TasksDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<TasksDbContext>>();
            services.RemoveAll<TasksDbContext>();
            services.RemoveAll<DbContextOptions<CatalogDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<CatalogDbContext>>();
            services.RemoveAll<CatalogDbContext>();
            services.RemoveAll<DbContextOptions<CustomersDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<CustomersDbContext>>();
            services.RemoveAll<CustomersDbContext>();
            services.RemoveAll<DbContextOptions<StaffDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<StaffDbContext>>();
            services.RemoveAll<StaffDbContext>();
            services.RemoveAll<DbContextOptions<BillingDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<BillingDbContext>>();
            services.RemoveAll<BillingDbContext>();
            services.RemoveAll<IEmailSender>();
            services.AddDbContext<AuditDbContext>(options => options.UseInMemoryDatabase(auditDatabaseName));
            services.AddDbContext<AuthDbContext>(options => options.UseInMemoryDatabase(databaseName));
            services.AddDbContext<TenantsDbContext>(options => options.UseInMemoryDatabase(tenantsDatabaseName));
            services.AddDbContext<MembershipsDbContext>(options => options.UseInMemoryDatabase(membershipsDatabaseName));
            services.AddDbContext<TasksDbContext>(options => options.UseInMemoryDatabase(tasksDatabaseName));
            services.AddDbContext<CatalogDbContext>(options => options.UseInMemoryDatabase(catalogDatabaseName));
            services.AddDbContext<CustomersDbContext>(options => options.UseInMemoryDatabase($"{databaseName}-customers"));
            services.AddDbContext<StaffDbContext>(options => options.UseInMemoryDatabase($"{databaseName}-staff"));
            services.AddDbContext<BillingDbContext>(options => options.UseInMemoryDatabase(billingDatabaseName));
            services.AddSingleton<IEmailSender>(EmailSender);
            if (timeProvider is not null)
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(timeProvider);
            }
            if (useMutableDemoOptions)
            {
                services.RemoveAll<IOptionsMonitor<DemoModeOptions>>();
                services.AddSingleton<IOptionsMonitor<DemoModeOptions>>(demoModeOptions);
            }
            services.AddSingleton<ILoggerProvider>(Logs);
            if (immediateStampValidation)
                services.Configure<SecurityStampValidatorOptions>(options =>
                    options.ValidationInterval = TimeSpan.Zero);
            if (failAuditWrites)
            {
                services.RemoveAll<IAuditEventWriter>();
                services.AddSingleton<IAuditEventWriter, ThrowingAuditEventWriter>();
            }
            if (tokenLifespan is not null)
            {
                services.Configure<DataProtectionTokenProviderOptions>(options =>
                    options.TokenLifespan = tokenLifespan.Value);
            }
        });
    }

    public HttpClient CreateHttpsClient()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true
        });
    }

    public void ReleaseDeliveries() => EmailSender.Release();
    public void DisableDemoMode() => demoModeOptions.Disable();
    public void MakeDemoModeInconsistent() => demoModeOptions.MakeInconsistent();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            openIddictCredentials?.Dispose();
        }
    }

    public async Task<IReadOnlyCollection<EmailMessage>> WaitForMessageCountAsync(
        int count,
        TimeSpan? timeout = null)
    {
        var deadline = DateTimeOffset.UtcNow + (timeout ?? TimeSpan.FromSeconds(3));
        while (EmailSender.Messages.Count < count && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(25);
        }

        Assert.True(EmailSender.Messages.Count >= count,
            $"Expected {count} email attempts but observed {EmailSender.Messages.Count}.");
        return EmailSender.Messages;
    }

    public async Task SeedAsync(params AuthUserEntity[] users)
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AuditDbContext>().Database.EnsureCreatedAsync();
        var context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await context.Database.EnsureCreatedAsync();
        await scope.ServiceProvider.GetRequiredService<OpenIddictSeeder>().SeedAsync(CancellationToken.None);
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<AuthUserEntity>>();
        foreach (var user in users)
        {
            var result = await manager.CreateAsync(user, SeedPassword);
            Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Code)));
        }
    }

    public async Task SeedDemoAsync()
    {
        using var scope = Services.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var audit = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
        var tenants = scope.ServiceProvider.GetRequiredService<TenantsDbContext>();
        var memberships = scope.ServiceProvider.GetRequiredService<MembershipsDbContext>();
        var tasks = scope.ServiceProvider.GetRequiredService<TasksDbContext>();
        var billing = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        await audit.Database.EnsureCreatedAsync();
        await auth.Database.EnsureCreatedAsync();
        await tenants.Database.EnsureCreatedAsync();
        await memberships.Database.EnsureCreatedAsync();
        await tasks.Database.EnsureCreatedAsync();
        await billing.Database.EnsureCreatedAsync();
        await scope.ServiceProvider.GetRequiredService<OpenIddictSeeder>().SeedAsync(CancellationToken.None);
        await scope.ServiceProvider.GetRequiredService<IPublishedDemoSeedOrchestrator>()
            .SeedAsync(CancellationToken.None);
    }

    private sealed class MutableDemoModeOptions(bool enabled, string password) : IOptionsMonitor<DemoModeOptions>
    {
        private DemoModeOptions value = new() { Enabled = enabled, Password = password };

        public DemoModeOptions CurrentValue => value;
        public DemoModeOptions Get(string? name) => value;
        public IDisposable OnChange(Action<DemoModeOptions, string?> listener) => EmptyDisposable.Instance;
        public void Disable() => value = new DemoModeOptions { Enabled = false, Password = value.Password };
        public void MakeInconsistent() => value = new DemoModeOptions { Enabled = true, Password = "invalid" };

        private sealed class EmptyDisposable : IDisposable
        {
            public static readonly EmptyDisposable Instance = new();
            public void Dispose() { }
        }
    }
}

public sealed class ThrowingAuditEventWriter : IAuditEventWriter
{
    public Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromException(new AuditWriteException(
            "Injected audit persistence failure.", new TimeoutException("Injected timeout.")));
    }

    public Task WriteAsync(
        AuditEvent auditEvent,
        SaaS.Shared.Persistence.SharedRelationalTransaction transaction,
        CancellationToken cancellationToken) => WriteAsync(auditEvent, cancellationToken);
}

public sealed class ManualTestTimeProvider(DateTimeOffset now) : TimeProvider
{
    private DateTimeOffset current = now;
    public override DateTimeOffset GetUtcNow() => current;
    public void Advance(TimeSpan duration) => current = current.Add(duration);
}

public sealed class RecordingEmailSender(
    EmailDeliveryStatus deliveryStatus,
    bool blockDelivery) : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> messages = new();
    private readonly TaskCompletionSource deliveryGate =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IReadOnlyCollection<EmailMessage> Messages => messages.ToArray();
    public EmailDeliveryStatus DeliveryStatus { get; set; } = deliveryStatus;
    public void Release() => deliveryGate.TrySetResult();

    public async Task<EmailDeliveryResult> SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        messages.Enqueue(message);
        if (blockDelivery)
        {
            await deliveryGate.Task.WaitAsync(cancellationToken);
        }

        return new EmailDeliveryResult(DeliveryStatus);
    }
}

public sealed class RecordingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<string> messages = new();
    public IReadOnlyCollection<string> Messages => messages.ToArray();
    public ILogger CreateLogger(string categoryName) => new RecordingLogger(messages);
    public void Dispose() { }

    private sealed class RecordingLogger(ConcurrentQueue<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            messages.Enqueue(formatter(state, exception));
    }
}
