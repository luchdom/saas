namespace SaaS.Infrastructure.Email;

public sealed record EmailVerificationTemplateData(
    string RecipientName,
    Uri VerificationLink);
