namespace SaaS.Infrastructure.Authentication;

public sealed record PlatformPermissionSnapshot(
    PlatformRole Role,
    bool CanReadAcrossTenants,
    bool CanWriteAcrossTenants,
    bool CanManageUsers,
    bool CanManageRoles);
