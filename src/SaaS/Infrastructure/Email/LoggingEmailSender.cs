namespace SaaS.Infrastructure.Email;

public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task<EmailDeliveryResult> SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        logger.LogInformation("Email delivery is disabled; the message was not sent.");
        return Task.FromResult(EmailDeliveryResult.Skipped);
    }
}
