namespace SaaS.Infrastructure.Email;

public sealed record UserInvitationTemplateData(
    string RecipientName,
    string InviterName,
    string TenantName,
    Uri InvitationLink);
