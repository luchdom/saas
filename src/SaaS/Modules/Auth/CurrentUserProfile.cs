using SaaS.Infrastructure.Authentication;

namespace SaaS.Modules.Auth;

public sealed record CurrentUserProfile(
    string UserId,
    string AccountDisplayName,
    string ActorUserId,
    string ActorAccountDisplayName,
    PlatformRole ActorRole,
    string EffectiveUserId,
    string EffectiveAccountDisplayName,
    PlatformRole EffectiveRole,
    bool IsAssisted,
    Guid? AssistedAccessSessionId,
    Guid? AssistedTenantId,
    PlatformPermissionSnapshot Permissions,
    IReadOnlyList<CurrentUserMembership> Memberships);
