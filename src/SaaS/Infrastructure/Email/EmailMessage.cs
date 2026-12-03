namespace SaaS.Infrastructure.Email;

public sealed record EmailMessage(
    string Recipient,
    string Subject,
    string? PlainTextBody = null,
    string? HtmlBody = null);
