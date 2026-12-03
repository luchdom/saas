using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaaS.Infrastructure.Email;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Shared.Configuration;
namespace SaaS.Modules.Auth;
public sealed class VerificationEmailDeliveryWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    IOptions<AuthenticationOptions> authenticationOptions,
    ILogger<VerificationEmailDeliveryWorker> logger) : BackgroundService
{
    private const int MaxAttempts = 5;
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(30);
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await ProcessNextAsync(stoppingToken))
                {
                    continue;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                logger.LogError("Verification email delivery worker iteration failed.");
            }
            await Task.Delay(TimeSpan.FromMilliseconds(authenticationOptions.Value
                .VerificationEmailDeliveryPollMilliseconds), timeProvider, stoppingToken);
        }
    }
    internal async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        var claim = await TryClaimAsync(cancellationToken);
        if (claim is null)
        {
            return false;
        }
        await DeliverAsync(claim.Value.Id, claim.Value.Token, cancellationToken);
        return true;
    }
    private async Task<(string Id, string Token)?> TryClaimAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var now = timeProvider.GetUtcNow();
        var due = dbContext.VerificationEmailDeliveries.Where(delivery =>
            delivery.CompletedAtUtc == null &&
            delivery.NextAttemptAtUtc <= now &&
            (delivery.LockedUntilUtc == null || delivery.LockedUntilUtc <= now));
        var candidateId = await due.OrderBy(delivery => delivery.NextAttemptAtUtc)
            .ThenBy(delivery => delivery.RequestedAtUtc)
            .Select(delivery => delivery.Id).FirstOrDefaultAsync(cancellationToken);
        if (candidateId is null)
            return null;
        if (dbContext.Database.IsRelational())
        {
            var exhausted = await due.Where(delivery =>
                    delivery.Id == candidateId && delivery.AttemptCount >= MaxAttempts)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(delivery => delivery.CompletedAtUtc, now)
                    .SetProperty(delivery => delivery.CompletionStatus, "Exhausted")
                    .SetProperty(delivery => delivery.LockToken, (string?)null)
                    .SetProperty(delivery => delivery.LockedUntilUtc, (DateTimeOffset?)null), cancellationToken);
            if (exhausted == 1)
                return null;
        }
        var token = Guid.NewGuid().ToString("N");
        if (dbContext.Database.IsRelational())
        {
            var claimed = await due.Where(delivery =>
                    delivery.Id == candidateId && delivery.AttemptCount < MaxAttempts)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(delivery => delivery.LockToken, token)
                    .SetProperty(delivery => delivery.LockedUntilUtc, now.Add(LeaseDuration))
                    .SetProperty(delivery => delivery.AttemptCount,
                        delivery => delivery.AttemptCount + 1), cancellationToken);
            return claimed == 1 ? (candidateId, token) : null;
        }
        var delivery = await dbContext.VerificationEmailDeliveries
            .SingleAsync(item => item.Id == candidateId, cancellationToken);
        if (delivery.AttemptCount >= MaxAttempts)
        {
            Complete(delivery, "Exhausted");
            await dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }
        delivery.LockToken = token;
        delivery.LockedUntilUtc = now.Add(LeaseDuration);
        delivery.AttemptCount++;
        await dbContext.SaveChangesAsync(cancellationToken);
        return (candidateId, token);
    }
    private async Task DeliverAsync(
        string deliveryId, string lockToken, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var delivery = await dbContext.VerificationEmailDeliveries
            .Include(item => item.User)
            .SingleOrDefaultAsync(
                item => item.Id == deliveryId && item.LockToken == lockToken,
                cancellationToken);
        if (delivery is null)
            return;
        if (delivery.User.Status is not AuthAccountStatus.Pending ||
            delivery.User.EmailConfirmed)
        {
            Complete(delivery, "NotRequired");
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }
        EmailDeliveryResult result;
        try
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<AuthUserEntity>>();
            var token = await userManager.GenerateEmailConfirmationTokenAsync(delivery.User);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var issuer = new Uri(authenticationOptions.Value.Issuer, UriKind.Absolute);
            var endpoint = new Uri(
                $"{issuer.AbsoluteUri.TrimEnd('/')}/Account/VerifyEmail",
                UriKind.Absolute);
            var link = new Uri(QueryHelpers.AddQueryString(endpoint.AbsoluteUri,
                new Dictionary<string, string?> { ["userId"] = delivery.UserId, ["code"] = encodedToken }));
            var rendered = TransactionalEmailTemplates.RenderEmailVerification(
                new EmailVerificationTemplateData(delivery.User.DisplayName, link));
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(SendTimeout);
            result = await scope.ServiceProvider.GetRequiredService<IEmailSender>()
                .SendAsync(rendered.CreateMessage(delivery.User.Email!), timeout.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            RetryOrExhaust(delivery);
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogWarning("Verification email delivery {DeliveryId} failed attempt {AttemptCount}.",
                delivery.Id, delivery.AttemptCount);
            return;
        }
        if (result.Status is EmailDeliveryStatus.Failed)
            RetryOrExhaust(delivery);
        else
            Complete(delivery, result.Status.ToString());
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Verification email delivery {DeliveryId} provider returned {DeliveryStatus}.",
            delivery.Id, result.Status);
    }
    private void RetryOrExhaust(VerificationEmailDeliveryEntity delivery)
    {
        if (delivery.AttemptCount >= MaxAttempts)
        {
            Complete(delivery, "Exhausted");
            return;
        }
        var delay = Math.Min(authenticationOptions.Value.VerificationEmailDeliveryRetrySeconds *
            Math.Pow(2, Math.Max(0, delivery.AttemptCount - 1)), 3600);
        delivery.NextAttemptAtUtc = timeProvider.GetUtcNow().AddSeconds(delay);
        delivery.LockToken = null;
        delivery.LockedUntilUtc = null;
    }
    private void Complete(VerificationEmailDeliveryEntity delivery, string status)
    {
        delivery.CompletedAtUtc = timeProvider.GetUtcNow();
        delivery.CompletionStatus = status;
        delivery.LockToken = null;
        delivery.LockedUntilUtc = null;
    }
}
