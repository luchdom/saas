using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using SaaS.Modules.Auth.Register;
using SaaS.Shared.Constants;

namespace SaaS.Areas.Identity.Pages.Account;

[AllowAnonymous]
[EnableRateLimiting(AccountRateLimitPolicyNames.Registration)]
public sealed class RegisterModel(ISender sender) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public string ReturnUrl { get; set; } = "/";

    public IActionResult OnGet()
    {
        ReturnUrl = LocalReturnUrl(Request.Query["returnUrl"]);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ReturnUrl = LocalReturnUrl(ReturnUrl);
        ModelState.Remove(nameof(ReturnUrl));
        if (!ModelState.IsValid)
        {
            return Page();
        }

        _ = await sender.Send(
            new RegisterAccountCommand(Input.DisplayName, Input.Email, Input.Password),
            cancellationToken);

        Input.Password = string.Empty;
        Input.ConfirmPassword = string.Empty;
        ModelState.Remove("Input.Password");
        ModelState.Remove("Input.ConfirmPassword");
        return ReturnUrl == "/"
            ? Redirect("/Account/Verify")
            : Redirect(QueryHelpers.AddQueryString("/Account/Verify", "returnUrl", ReturnUrl));
    }

    private string LocalReturnUrl(string? candidate) =>
        !string.IsNullOrWhiteSpace(candidate) &&
        candidate.StartsWith("/", StringComparison.Ordinal) &&
        !candidate.StartsWith("//", StringComparison.Ordinal) &&
        !candidate.StartsWith("/\\", StringComparison.Ordinal) &&
        Url.IsLocalUrl(candidate)
            ? candidate
            : "/";

    public sealed class InputModel
    {
        [Required, StringLength(200)]
        public string DisplayName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(12), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
