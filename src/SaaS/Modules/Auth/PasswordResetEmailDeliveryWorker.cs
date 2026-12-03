using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using SaaS.Infrastructure.Email;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Shared.Configuration;

namespace SaaS.Modules.Auth;

public sealed class PasswordResetEmailDeliveryWorker(
    PasswordResetEmailDeliveryQueue queue,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    IOptions<AuthenticationOptions> authenticationOptions,
    ILogger<PasswordResetEmailDeliveryWorker> logger) : BackgroundService
{
    private const int MaxAttempts = 3;
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var delivery in queue.ReadAllAsync(stoppingToken))
        {
            var shouldRetry = await TryDeliverAsync(delivery, stoppingToken);
            if (!shouldRetry || delivery.Attempt >= MaxAttempts)
            {
                continue;
            }

            await Task.Delay(
                TimeSpan.FromSeconds(Math.Pow(2, delivery.Attempt - 1)),
                timeProvider,
                stoppingToken);
            if (!queue.TryRetry(delivery with { Attempt = delivery.Attempt + 1 }))
            {
                logger.LogWarning("Password reset delivery retry was discarded because the queue is full.");
            }
        }
    }

    private async Task<bool> TryDeliverAsync(
        PasswordResetDelivery delivery,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        try
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AuthUserEntity>>();
            var user = await userManager.FindByIdAsync(delivery.UserId);
            if (user is null ||
                user.Status is not AuthAccountStatus.Active ||
                !user.EmailConfirmed ||
                string.IsNullOrWhiteSpace(user.Email))
            {
                return false;
            }

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var issuer = new Uri(authenticationOptions.Value.Issuer, UriKind.Absolute);
            var endpoint = new Uri(
                $"{issuer.AbsoluteUri.TrimEnd('/')}/Account/ResetPassword",
                UriKind.Absolute);
            var link = new Uri(QueryHelpers.AddQueryString(
                endpoint.AbsoluteUri,
                new Dictionary<string, string?>
                {
                    ["userId"] = user.Id,
                    ["code"] = code
                }));
            var rendered = TransactionalEmailTemplates.RenderPasswordReset(
                new PasswordResetTemplateData(user.DisplayName, link));
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(SendTimeout);
            var result = await scope.ServiceProvider.GetRequiredService<IEmailSender>()
                .SendAsync(rendered.CreateMessage(user.Email), timeout.Token);
            logger.LogInformation(
                "Password reset email provider returned {DeliveryStatus} on attempt {Attempt}.",
                result.Status,
                delivery.Attempt);
            return result.Status is EmailDeliveryStatus.Failed;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            logger.LogWarning(
                "Password reset email delivery failed on attempt {Attempt}.",
                delivery.Attempt);
            return true;
        }
    }
}
