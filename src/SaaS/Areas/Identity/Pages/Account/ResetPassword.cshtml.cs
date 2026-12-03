using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SaaS.Modules.Auth.ResetPassword;

namespace SaaS.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class ResetPasswordModel(ISender sender) : PageModel
{
    private const int MaximumUserIdLength = 128;
    private const int MaximumCodeLength = 4096;

    [BindProperty]
    public string UserId { get; set; } = string.Empty;

    [BindProperty]
    public string Code { get; set; } = string.Empty;

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public ResetPageState State { get; private set; }

    public void OnGet(string? userId, string? code)
    {
        ProtectResponse();
        UserId = userId ?? string.Empty;
        Code = code ?? string.Empty;
        State = HasBoundedInput(UserId, Code) ? ResetPageState.Ready : ResetPageState.Failed;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ProtectResponse();
        State = ResetPageState.Failed;
        if (!HasBoundedInput(UserId, Code) || !ModelState.IsValid)
        {
            State = HasBoundedInput(UserId, Code) ? ResetPageState.Ready : ResetPageState.Failed;
            return Page();
        }

        var result = await sender.Send(
            new ResetPasswordCommand(UserId, Code, Input.Password),
            cancellationToken);
        State = result.IsSuccess ? ResetPageState.Succeeded : ResetPageState.Failed;
        UserId = Code = Input.Password = Input.ConfirmPassword = string.Empty;
        ModelState.Clear();
        return Page();
    }

    private void ProtectResponse()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";
    }

    private static bool HasBoundedInput(string userId, string code) =>
        !string.IsNullOrWhiteSpace(userId) &&
        userId.Length <= MaximumUserIdLength &&
        !string.IsNullOrWhiteSpace(code) &&
        code.Length <= MaximumCodeLength;

    public sealed class InputModel
    {
        [Required, StringLength(256, MinimumLength = 12), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required, StringLength(256), DataType(DataType.Password), Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public enum ResetPageState
    {
        Ready,
        Succeeded,
        Failed
    }
}
