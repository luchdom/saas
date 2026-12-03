namespace SaaS.Infrastructure.Email;

public sealed record RenderedEmailTemplate(
    string Subject,
    string PlainTextBody,
    string HtmlBody)
{
    public EmailMessage CreateMessage(string recipient)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        return new EmailMessage(recipient, Subject, PlainTextBody, HtmlBody);
    }
}
