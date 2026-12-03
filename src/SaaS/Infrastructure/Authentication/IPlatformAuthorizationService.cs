namespace SaaS.Infrastructure.Authentication;

public interface IPlatformAuthorizationService
{
    PlatformPermissionSnapshot GetPermissions(PlatformRole role);

    bool HasAccess(PlatformRole role, PlatformAccessRequirement requirement);

    bool HasAccess(PlatformAccessContext context, PlatformAccessRequirement requirement);
}
