using Ardalis.Result;
using MediatR;
using Microsoft.AspNetCore.Identity;
using SaaS.Modules.Auth.Data.Entities;

namespace SaaS.Modules.Auth.RequestPasswordReset;

public sealed class RequestPasswordResetHandler(
    UserManager<AuthUserEntity> userManager,
    PasswordResetEmailDeliveryQueue deliveryQueue,
    TimeProvider timeProvider) : IRequestHandler<RequestPasswordResetCommand, Result>
{
    private static readonly TimeSpan MinimumResponseDuration = TimeSpan.FromMilliseconds(250);

    public async Task<Result> Handle(
        RequestPasswordResetCommand request,
        CancellationToken cancellationToken)
    {
        var startedAt = timeProvider.GetTimestamp();
        try
        {
            var user = await userManager.FindByEmailAsync(request.Email.Trim());
            var eligible = user is
            {
                Status: AuthAccountStatus.Active,
                EmailConfirmed: true
            } && !string.IsNullOrWhiteSpace(user.Email);
            deliveryQueue.TryEnqueue(
                user?.Id ?? PasswordResetEmailDeliveryQueue.DummyUserId,
                eligible,
                timeProvider.GetUtcNow());
            return Result.Success();
        }
        finally
        {
            var remaining = MinimumResponseDuration - timeProvider.GetElapsedTime(startedAt);
            if (remaining > TimeSpan.Zero)
            {
                await Task.Delay(remaining, timeProvider, cancellationToken);
            }
        }
    }
}
