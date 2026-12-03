using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using Microsoft.Extensions.Options;

namespace SaaS.Infrastructure.Email;

internal sealed class SmtpTransport(IOptions<EmailOptions> options) : ISmtpTransport
{
    private readonly EmailOptions _options = options.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var mailMessage = CreateMailMessage(message);
        using var client = new SmtpClient(_options.Host!, _options.Port)
        {
            DeliveryMethod = SmtpDeliveryMethod.Network,
            EnableSsl = _options.UseTls
        };

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            client.Credentials = new NetworkCredential(_options.Username, _options.Password);
        }

        await client.SendMailAsync(mailMessage, cancellationToken);
    }

    private MailMessage CreateMailMessage(EmailMessage message)
    {
        var mailMessage = new MailMessage
        {
            From = string.IsNullOrWhiteSpace(_options.FromName)
                ? new MailAddress(_options.FromAddress!)
                : new MailAddress(_options.FromAddress!, _options.FromName),
            Subject = message.Subject,
            Body = message.PlainTextBody ?? message.HtmlBody ?? string.Empty,
            IsBodyHtml = message.PlainTextBody is null && message.HtmlBody is not null
        };
        mailMessage.To.Add(new MailAddress(message.Recipient));

        if (message.PlainTextBody is not null && message.HtmlBody is not null)
        {
            mailMessage.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
                message.PlainTextBody,
                null,
                MediaTypeNames.Text.Plain));
            mailMessage.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
                message.HtmlBody,
                null,
                MediaTypeNames.Text.Html));
        }

        return mailMessage;
    }
}
