namespace SaaS.Modules.Auth.GetMe;

public sealed record GetMeTenantMembershipResponse(
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    string TenantStatus,
    string Role,
    DateTime CreatedAtUtc);
