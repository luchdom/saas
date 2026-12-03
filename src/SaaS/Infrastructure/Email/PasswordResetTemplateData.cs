namespace SaaS.Infrastructure.Email;

public sealed record PasswordResetTemplateData(
    string RecipientName,
    Uri ResetLink);
