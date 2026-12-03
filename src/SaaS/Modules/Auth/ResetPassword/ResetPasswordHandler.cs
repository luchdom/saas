using System.Text;
using Ardalis.Result;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.Entities;

namespace SaaS.Modules.Auth.ResetPassword;

public sealed class ResetPasswordHandler(
    UserManager<AuthUserEntity> userManager,
    IOpenIddictAuthorizationManager authorizationManager,
    AuthDbContext dbContext)
    : IRequestHandler<ResetPasswordCommand, Result>
{
    private const int MaximumUserIdLength = 128;
    private const int MaximumCodeLength = 4096;

    public async Task<Result> Handle(
        ResetPasswordCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) ||
            request.UserId.Length > MaximumUserIdLength ||
            string.IsNullOrWhiteSpace(request.Code) ||
            request.Code.Length > MaximumCodeLength)
        {
            return Failed();
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Code));
        }
        catch (FormatException)
        {
            return Failed();
        }

        var user = await userManager.FindByIdAsync(request.UserId);
        if (user is null ||
            user.Status is not AuthAccountStatus.Active ||
            !user.EmailConfirmed)
        {
            return Failed();
        }

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var reset = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
        if (!reset.Succeeded)
        {
            return Failed();
        }

        await foreach (var authorization in authorizationManager.FindBySubjectAsync(
                           user.Id, cancellationToken))
        {
            if (!await authorizationManager.TryRevokeAsync(authorization, cancellationToken))
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                return Failed();
            }
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return Result.Success();
    }

    private static Result Failed() =>
        Result.Invalid(new ValidationError
        {
            Identifier = "PasswordReset",
            ErrorMessage = "This password reset link could not be used."
        });
}
