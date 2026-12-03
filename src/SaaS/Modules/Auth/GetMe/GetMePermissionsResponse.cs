namespace SaaS.Modules.Auth.GetMe;

public sealed record GetMePermissionsResponse(
    bool CanReadAcrossTenants,
    bool CanWriteAcrossTenants,
    bool CanManageUsers,
    bool CanManageRoles);
