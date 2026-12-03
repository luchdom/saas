using SaaS.Infrastructure.Authentication;

namespace SaaS.Modules.Memberships;

internal static class MembershipAuthorization
{
    internal static bool CanInspectTarget(
        IPlatformAuthorizationService platformAuthorizationService,
        MembershipAccount? actor,
        MembershipRole? actorTenantRole,
        MembershipOperation operation)
    {
        if (actor?.PlatformRole is PlatformRole.Admin)
        {
            return operation switch
            {
                MembershipOperation.ChangeRole => platformAuthorizationService.HasAccess(
                    PlatformRole.Admin, PlatformAccessRequirement.ManageRoles),
                MembershipOperation.Deactivate => platformAuthorizationService.HasAccess(
                    PlatformRole.Admin, PlatformAccessRequirement.ManageUsers),
                _ => false
            };
        }

        return actor?.PlatformRole is PlatformRole.User && actorTenantRole switch
        {
            MembershipRole.Owner => true,
            MembershipRole.Admin => operation is MembershipOperation.Deactivate,
            _ => false
        };
    }

    internal static bool CanMutate(
        IPlatformAuthorizationService platformAuthorizationService,
        MembershipAccount? actor,
        MembershipRole? actorTenantRole,
        MembershipOperation operation,
        MembershipRole? targetRole,
        MembershipRole? requestedRole)
    {
        if (actor is null || actor.PlatformRole is PlatformRole.Support)
        {
            return false;
        }

        if (actor.PlatformRole is PlatformRole.Admin)
        {
            var canManageUsers = platformAuthorizationService.HasAccess(
                PlatformRole.Admin, PlatformAccessRequirement.ManageUsers);
            var canManageRoles = platformAuthorizationService.HasAccess(
                PlatformRole.Admin, PlatformAccessRequirement.ManageRoles);
            return operation switch
            {
                MembershipOperation.Add => canManageUsers &&
                    (requestedRole is MembershipRole.Member || canManageRoles) &&
                    (targetRole is null || targetRole == requestedRole || canManageRoles),
                MembershipOperation.ChangeRole => canManageRoles,
                MembershipOperation.Deactivate => canManageUsers,
                _ => false
            };
        }

        if (actor.PlatformRole is not PlatformRole.User || actorTenantRole is null)
        {
            return false;
        }

        if (actorTenantRole is MembershipRole.Owner)
        {
            return true;
        }
        if (actorTenantRole is not MembershipRole.Admin)
        {
            return false;
        }

        return operation switch
        {
            MembershipOperation.Add => requestedRole is MembershipRole.Member &&
                targetRole is null or MembershipRole.Member,
            MembershipOperation.Deactivate => targetRole is MembershipRole.Member,
            _ => false
        };
    }
}
