namespace SaaS.Infrastructure.Authentication;

public enum PlatformAccessRequirement
{
    ReadTenantData = 1,
    WriteTenantData = 2,
    ManageUsers = 3,
    ManageRoles = 4,
    ManageBilling = 5,
    StartAssistedAccess = 6
}
