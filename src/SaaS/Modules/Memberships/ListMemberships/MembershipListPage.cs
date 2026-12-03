namespace SaaS.Modules.Memberships.ListMemberships;

public sealed record MembershipListPage(
    IReadOnlyList<MembershipListItem> Items,
    int Page,
    int PageSize,
    int TotalCount);
