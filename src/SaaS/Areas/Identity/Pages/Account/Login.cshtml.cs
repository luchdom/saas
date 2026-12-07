using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;
using AuthenticationOptions = SaaS.Shared.Configuration.AuthenticationOptions;

namespace SaaS.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class LoginModel(
    AuthSignInManager signInManager,
    IPasswordHasher<AuthUserEntity> passwordHasher,
    IAuditEventWriter auditEventWriter,
    TimeProvider timeProvider,
    IOptionsMonitor<DemoModeOptions> demoMode,
    IOptions<AuthenticationOptions> authentication,
    IWebHostEnvironment environment,
    IPublishedDemoProfileCatalog profileCatalog,
    ILogger<LoginModel> logger) : PageModel
{
    private static readonly AuthUserEntity DummyUser = new() { Id = "dummy-user" };
    private static readonly string DummyPasswordHash =
        new PasswordHasher<AuthUserEntity>().HashPassword(DummyUser, "Dummy-Password-9!");
    private const string GenericError =
        "We couldn't sign you in with those details. Check them and try again.";

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public string ReturnUrl { get; set; } = "/";

    public string? Notice { get; private set; }
    public bool IsDemoMode { get; private set; }
    public bool ShouldShowDemoSelector => IsDemoMode && !IsVerificationPage;
    public string? DemoAutofillPassword { get; private set; }
    public bool PrefilledDemoEmail { get; private set; }
    public string DemoSelectedProfileEmail { get; private set; } = string.Empty;
    public IReadOnlyList<PublishedDemoProfile> LoginSelectorProfiles => profileCatalog.LoginSelectorProfiles;
    public bool IsVerificationPage =>
        string.Equals(Request.Path.Value?.TrimEnd('/'), "/Account/Verify", StringComparison.OrdinalIgnoreCase);

    public void OnGet()
    {
        SetDemoMode();
        if (IsVerificationPage)
        {
            ReturnUrl = LocalReturnUrl(Request.Query["returnUrl"]);
            return;
        }

        ReturnUrl = LocalReturnUrl(Request.Query["returnUrl"]);
        if (ShouldShowDemoSelector)
        {
            var defaultProfile = LoginSelectorProfiles[0];
            Input.Email = defaultProfile.Email;
            DemoSelectedProfileEmail = defaultProfile.Email;
            PrefilledDemoEmail = true;
        }

        if (bool.TryParse(Request.Query["registered"], out var registered) && registered)
        {
            Notice = "Your account was created. Verify your email before signing in.";
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        SetDemoMode();
        ReturnUrl = LocalReturnUrl(ReturnUrl);
        ModelState.Remove(nameof(ReturnUrl));
        DemoSelectedProfileEmail = LoginSelectorProfiles
            .Any(profile => string.Equals(profile.Email, Input.Email, StringComparison.OrdinalIgnoreCase))
                ? Input.Email
                : LoginSelectorProfiles[0].Email;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await signInManager.UserManager.FindByEmailAsync(Input.Email.Trim());
        var result = user is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signInManager.CheckPasswordSignInAsync(user, Input.Password, lockoutOnFailure: true);
        if (user is null || result.IsNotAllowed || result.IsLockedOut)
        {
            passwordHasher.VerifyHashedPassword(DummyUser, DummyPasswordHash, Input.Password);
        }

        try
        {
            await auditEventWriter.WriteAsync(new AuditEvent(
                Guid.NewGuid(), result.Succeeded ? user!.Id : null, user?.Id, null,
                AuditActions.Login, result.Succeeded ? AuditOutcome.Succeeded : AuditOutcome.Denied,
                HttpContext.TraceIdentifier, timeProvider.GetUtcNow()), HttpContext.RequestAborted);
        }
        catch (AuditWriteException)
        {
            logger.LogError("Authentication audit write failed for correlation {CorrelationId}.",
                HttpContext.TraceIdentifier);
            result = Microsoft.AspNetCore.Identity.SignInResult.Failed;
        }

        if (result.Succeeded)
        {
            await signInManager.SignInWithClaimsAsync(
                user!,
                new AuthenticationProperties { IsPersistent = false },
                [new Claim(
                    OpenIddictConstants.Claims.AuthenticationTime,
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                    ClaimValueTypes.Integer64)]);
        }

        Input.Password = string.Empty;
        ModelState.Remove("Input.Password");
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, GenericError);
            return Page();
        }

        return LocalRedirect(ReturnUrl);
    }

    private string LocalReturnUrl(string? candidate) =>
        !string.IsNullOrWhiteSpace(candidate) &&
        candidate.StartsWith("/", StringComparison.Ordinal) &&
        !candidate.StartsWith("//", StringComparison.Ordinal) &&
        !candidate.StartsWith("/\\", StringComparison.Ordinal) &&
        Url.IsLocalUrl(candidate)
            ? candidate
            : "/";

    private void SetDemoMode()
    {
        var options = demoMode.CurrentValue;
        IsDemoMode = options.Enabled && DemoModeOptions.HasValidPassword(options.Password);
        if (!ShouldShowDemoSelector || !options.LocalAutofillEnabled || !environment.IsDevelopment())
            return;

        var origins = authentication.Value;
        if (!Uri.TryCreate(origins.Issuer, UriKind.Absolute, out var issuer) || !issuer.IsLoopback ||
            !Uri.TryCreate(origins.WebClientPublicUri, UriKind.Absolute, out var web) || !web.IsLoopback ||
            !string.Equals(Request.Scheme, issuer.Scheme, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Request.Host.Value, issuer.Authority, StringComparison.OrdinalIgnoreCase))
            return;

        Response.Headers.CacheControl = "no-store";
        DemoAutofillPassword = options.Password;
    }

    public sealed class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
