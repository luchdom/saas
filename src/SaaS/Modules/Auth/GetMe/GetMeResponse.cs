namespace SaaS.Modules.Auth.GetMe;

public sealed record GetMeResponse(
    string UserId,
    string AccountDisplayName,
    GetMeIdentityResponse Actor,
    GetMeIdentityResponse Effective,
    bool IsAssisted,
    Guid? AssistedAccessSessionId,
    Guid? AssistedTenantId,
    string PlatformRole,
    GetMePermissionsResponse Permissions,
    IReadOnlyList<GetMeTenantMembershipResponse> Memberships)
{
    public static GetMeResponse FromProfile(CurrentUserProfile profile)
    {
        return new GetMeResponse(
            profile.UserId,
            profile.AccountDisplayName,
            new GetMeIdentityResponse(
                profile.ActorUserId,
                profile.ActorAccountDisplayName,
                profile.ActorRole.ToString()),
            new GetMeIdentityResponse(
                profile.EffectiveUserId,
                profile.EffectiveAccountDisplayName,
                profile.EffectiveRole.ToString()),
            profile.IsAssisted,
            profile.AssistedAccessSessionId,
            profile.AssistedTenantId,
            profile.Permissions.Role.ToString(),
            new GetMePermissionsResponse(
                profile.Permissions.CanReadAcrossTenants,
                profile.Permissions.CanWriteAcrossTenants,
                profile.Permissions.CanManageUsers,
                profile.Permissions.CanManageRoles),
            profile.Memberships.Select(membership => new GetMeTenantMembershipResponse(
                membership.TenantId,
                membership.TenantName,
                membership.TenantSlug,
                membership.TenantStatus,
                membership.Membership.Role.ToString(),
                membership.Membership.CreatedAtUtc)).ToList());
    }
}
