using Ardalis.Result;
using MediatR;
using Microsoft.AspNetCore.Identity;
using SaaS.Modules.Auth.Data.Entities;

namespace SaaS.Modules.Auth.VerifyEmail;

public sealed class VerifyEmailHandler(UserManager<AuthUserEntity> userManager)
    : IRequestHandler<VerifyEmailCommand, Result<AuthUser>>
{
    private static readonly ValidationError InvalidVerification = new()
    {
        Identifier = "Verification",
        ErrorMessage = "Email verification could not be completed."
    };

    public async Task<Result<AuthUser>> Handle(
        VerifyEmailCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) ||
            string.IsNullOrWhiteSpace(request.Token))
        {
            return Result<AuthUser>.Invalid(InvalidVerification);
        }

        var user = await userManager.FindByIdAsync(request.UserId);
        if (user is null ||
            user.Status is not AuthAccountStatus.Pending ||
            user.EmailConfirmed)
        {
            return Result<AuthUser>.Invalid(InvalidVerification);
        }

        user.Status = AuthAccountStatus.Active;
        var confirmed = await userManager.ConfirmEmailAsync(user, request.Token);
        if (!confirmed.Succeeded)
        {
            user.Status = AuthAccountStatus.Pending;
            user.EmailConfirmed = false;
            return Result<AuthUser>.Invalid(InvalidVerification);
        }

        return Result<AuthUser>.Success(user.ToModel());
    }
}
