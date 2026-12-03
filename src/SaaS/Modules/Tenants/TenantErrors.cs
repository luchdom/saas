namespace SaaS.Modules.Tenants;

public static class TenantErrors
{
    public const string MissingSlug = "Tenant slug is required.";
    public const string MissingCurrentUser = "A current user context is required to list memberships.";
    public const string MissingTenantHeader = "A tenant header is required for tenant-aware operations.";
    public const string InvalidTenantHeader = "The tenant header value must be a valid GUID.";
    public const string NotFound = "The requested tenant could not be found.";
    public const string Inactive = "The requested tenant is inactive.";
    public const string MembershipRequired = "The current user does not belong to the requested tenant.";
}
