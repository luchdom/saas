namespace SaaS.Modules.Audit;

public static class AuditActions
{
    public const string Login = "auth.login";
    public const string AssistedAccessRequested = "auth.assisted_access.requested";
    public const string AssistedAccessStarted = "auth.assisted_access.started";
    public const string AssistedAccessDenied = "auth.assisted_access.denied";
    public const string AssistedAccessExpired = "auth.assisted_access.expired";
    public const string AssistedAccessEnded = "auth.assisted_access.ended";
    public const string MembershipAdded = "tenant.membership.added";
    public const string MembershipRoleChanged = "tenant.membership.role_changed";
    public const string MembershipDeactivated = "tenant.membership.deactivated";

    public static bool IsDefined(string action) => action is Login or
        AssistedAccessRequested or AssistedAccessStarted or AssistedAccessDenied or
        AssistedAccessExpired or AssistedAccessEnded or MembershipAdded or
        MembershipRoleChanged or MembershipDeactivated;

    public static bool IsAssistedAccess(string action) => action is
        AssistedAccessRequested or AssistedAccessStarted or AssistedAccessDenied or
        AssistedAccessExpired or AssistedAccessEnded;

    public static bool IsAssistedDecision(string action) => action is
        AssistedAccessStarted or AssistedAccessDenied;

    public static bool IsAssistedTerminal(string action) => action is
        AssistedAccessDenied or AssistedAccessExpired or AssistedAccessEnded;

    public static bool IsMembership(string action) => action is
        MembershipAdded or MembershipRoleChanged or MembershipDeactivated;
}
