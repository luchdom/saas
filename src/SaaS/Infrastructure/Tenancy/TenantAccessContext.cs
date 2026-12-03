using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants;

namespace SaaS.Infrastructure.Tenancy;

public sealed record TenantAccessContext(
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    TenantStatus TenantStatus,
    string UserId,
    PlatformRole PlatformRole,
    MembershipRole? TenantRole,
    TenantResolutionSource ResolutionSource);
