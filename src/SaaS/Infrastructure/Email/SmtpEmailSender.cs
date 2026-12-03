namespace SaaS.Infrastructure.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly ISmtpTransport _transport;
    private readonly ILogger<SmtpEmailSender> _logger;

    internal SmtpEmailSender(
        ISmtpTransport transport,
        ILogger<SmtpEmailSender> logger)
    {
        _transport = transport;
        _logger = logger;
    }

    public async Task<EmailDeliveryResult> SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        try
        {
            await _transport.SendAsync(message, cancellationToken);
            return EmailDeliveryResult.Sent;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                "Email delivery failed safely ({FailureType}); no message data was logged.",
                exception.GetType().Name);
            return EmailDeliveryResult.Failed;
        }
    }
}

internal interface ISmtpTransport
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
