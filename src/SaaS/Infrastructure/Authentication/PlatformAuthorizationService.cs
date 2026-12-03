namespace SaaS.Infrastructure.Authentication;

public sealed class PlatformAuthorizationService : IPlatformAuthorizationService
{
    public PlatformPermissionSnapshot GetPermissions(PlatformRole role)
    {
        return role switch
        {
            PlatformRole.Admin => new PlatformPermissionSnapshot(role, true, true, true, true),
            PlatformRole.Support => new PlatformPermissionSnapshot(role, true, false, false, false),
            _ => new PlatformPermissionSnapshot(PlatformRole.User, false, false, false, false)
        };
    }

    public bool HasAccess(PlatformRole role, PlatformAccessRequirement requirement)
    {
        var permissions = GetPermissions(role);
        return requirement switch
        {
            PlatformAccessRequirement.ReadTenantData => permissions.CanReadAcrossTenants,
            PlatformAccessRequirement.WriteTenantData => permissions.CanWriteAcrossTenants,
            PlatformAccessRequirement.ManageUsers => permissions.CanManageUsers,
            PlatformAccessRequirement.ManageRoles => permissions.CanManageRoles,
            PlatformAccessRequirement.ManageBilling => role == PlatformRole.Admin,
            PlatformAccessRequirement.StartAssistedAccess => role is PlatformRole.Support or PlatformRole.Admin,
            _ => false
        };
    }

    public bool HasAccess(PlatformAccessContext context, PlatformAccessRequirement requirement)
    {
        if (context.IsAssisted && requirement is
            PlatformAccessRequirement.ManageUsers or
            PlatformAccessRequirement.ManageRoles or
            PlatformAccessRequirement.ManageBilling or
            PlatformAccessRequirement.StartAssistedAccess)
        {
            return false;
        }

        return HasAccess(context.EffectiveRole, requirement);
    }
}
