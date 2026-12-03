using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;

namespace SaaS.Modules.Auth.GetAssistedAccessTargets;

public sealed record AssistedAccessTarget(
    string UserId,
    string DisplayName,
    PlatformRole PlatformRole,
    MembershipRole TenantRole);
