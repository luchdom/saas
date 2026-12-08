namespace SaaS.Modules.Audit;

public static class AuditActions
{
    public const string Login = "auth.login";
    public const string PosShopProvisioned = "tenant.pos_shop.provisioned";
    public const string AssistedAccessRequested = "auth.assisted_access.requested";
    public const string AssistedAccessStarted = "auth.assisted_access.started";
    public const string AssistedAccessDenied = "auth.assisted_access.denied";
    public const string AssistedAccessExpired = "auth.assisted_access.expired";
    public const string AssistedAccessEnded = "auth.assisted_access.ended";
    public const string MembershipAdded = "tenant.membership.added";
    public const string MembershipRoleChanged = "tenant.membership.role_changed";
    public const string MembershipDeactivated = "tenant.membership.deactivated";
    public const string CatalogTaxRateRegistered = "catalog.manage.tax_rate.registered";
    public const string CatalogItemCreated = "catalog.manage.item.created";
    public const string CatalogItemUpdated = "catalog.manage.item.updated";
    public const string CatalogItemArchived = "catalog.manage.item.archived";
    public const string CustomerCreated = "customers.profile.created";
    public const string CustomerUpdated = "customers.profile.updated";
    public const string CustomerArchived = "customers.profile.archived";
    public const string StaffCreated = "staff.profile.created";
    public const string StaffUpdated = "staff.profile.updated";
    public const string StaffArchived = "staff.profile.archived";

    public const string SaleDraftUpdated = "orders.sale_draft.updated";
    public const string SaleDraftParked = "orders.sale_draft.parked";
    public const string SaleDraftResumed = "orders.sale_draft.resumed";
    public const string SaleDraftDiscarded = "orders.sale_draft.discarded";
    public const string SaleDraftCleared = "orders.sale_draft.cleared";
    public const string SaleDraftReviewed = "orders.sale_draft.reviewed";

    public static bool IsDefined(string action) => action is Login or PosShopProvisioned or
        AssistedAccessRequested or AssistedAccessStarted or AssistedAccessDenied or
        AssistedAccessExpired or AssistedAccessEnded or MembershipAdded or
        MembershipRoleChanged or MembershipDeactivated or CatalogTaxRateRegistered or
        CatalogItemCreated or CatalogItemUpdated or CatalogItemArchived or
        CustomerCreated or CustomerUpdated or CustomerArchived or
        StaffCreated or StaffUpdated or StaffArchived or SaleDraftUpdated or SaleDraftParked or
        SaleDraftResumed or SaleDraftDiscarded or SaleDraftCleared or SaleDraftReviewed;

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
