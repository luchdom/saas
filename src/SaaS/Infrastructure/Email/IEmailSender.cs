namespace SaaS.Infrastructure.Email;

public interface IEmailSender
{
    Task<EmailDeliveryResult> SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default);
}
