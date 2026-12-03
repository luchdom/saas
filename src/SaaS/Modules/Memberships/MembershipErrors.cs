namespace SaaS.Modules.Memberships;

public static class MembershipErrors
{
    public const string NotFound = "The requested membership or account is unavailable.";
    public const string AlreadyActive = "The account already has an active membership in this tenant.";
    public const string AlreadyInactive = "The membership is already inactive.";
    public const string StaleVersion = "The membership changed before this request completed.";
    public const string FinalOwner = "The final active tenant owner cannot be removed or demoted.";
    public const string NoRoleChange = "The requested membership already has this role.";
    public const string SearchTooBroad = "The membership search is too broad; refine the query.";
    public const string ConcurrentAuthorityChange = "Authorization state changed before this request completed.";
}
