using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using SaaS.Modules.Auth.RequestPasswordReset;
using SaaS.Shared.Constants;

namespace SaaS.Areas.Identity.Pages.Account;

[AllowAnonymous]
[EnableRateLimiting(AccountRateLimitPolicyNames.PasswordRecovery)]
public sealed class ForgotPasswordModel(ISender sender) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool RequestAccepted { get; private set; }

    public void OnGet() => ProtectResponse();

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ProtectResponse();
        if (!ModelState.IsValid)
        {
            return Page();
        }

        await sender.Send(new RequestPasswordResetCommand(Input.Email), cancellationToken);
        Input.Email = string.Empty;
        ModelState.Clear();
        RequestAccepted = true;
        return Page();
    }

    private void ProtectResponse()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";
    }

    public sealed class InputModel
    {
        [Required, EmailAddress, StringLength(320)]
        public string Email { get; set; } = string.Empty;
    }
}
