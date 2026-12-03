using System.Text;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using SaaS.Modules.Auth.VerifyEmail;

namespace SaaS.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class VerifyEmailModel(ISender sender) : PageModel
{
    private const int MaximumUserIdLength = 128;
    private const int MaximumCodeLength = 4096;

    [BindProperty]
    public string UserId { get; set; } = string.Empty;

    [BindProperty]
    public string Code { get; set; } = string.Empty;

    public VerificationPageState State { get; private set; }

    public void OnGet(string? userId, string? code)
    {
        UserId = userId ?? string.Empty;
        Code = code ?? string.Empty;
        State = HasBoundedInput(UserId, Code)
            ? VerificationPageState.Ready
            : VerificationPageState.Failed;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        State = VerificationPageState.Failed;
        if (!HasBoundedInput(UserId, Code))
        {
            return Page();
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Code));
        }
        catch (FormatException)
        {
            return Page();
        }

        var result = await sender.Send(
            new VerifyEmailCommand(UserId, token),
            cancellationToken);

        State = result.IsSuccess
            ? VerificationPageState.Succeeded
            : VerificationPageState.Failed;
        UserId = string.Empty;
        Code = string.Empty;
        return Page();
    }

    private static bool HasBoundedInput(string userId, string code) =>
        !string.IsNullOrWhiteSpace(userId) &&
        userId.Length <= MaximumUserIdLength &&
        !string.IsNullOrWhiteSpace(code) &&
        code.Length <= MaximumCodeLength;

    public enum VerificationPageState
    {
        Ready,
        Succeeded,
        Failed
    }
}
