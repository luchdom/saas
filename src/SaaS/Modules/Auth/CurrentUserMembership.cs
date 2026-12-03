using SaaS.Modules.Memberships;

namespace SaaS.Modules.Auth;

public sealed record CurrentUserMembership(
    Membership Membership,
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    string TenantStatus);
