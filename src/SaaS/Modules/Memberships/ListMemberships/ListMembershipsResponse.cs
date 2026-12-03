namespace SaaS.Modules.Memberships.ListMemberships;

public sealed record ListMembershipsResponse(
    IReadOnlyList<ListMembershipItemResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static ListMembershipsResponse FromPage(MembershipListPage page) => new(
        page.Items.Select(item => new ListMembershipItemResponse(
            item.Membership.Id,
            item.Membership.UserId,
            item.Account?.Email,
            item.Account?.DisplayName ?? "Unavailable account",
            item.Membership.Role.ToString(),
            item.Membership.Status.ToString(),
            item.Membership.CreatedAtUtc,
            item.Membership.UpdatedAtUtc,
            item.Membership.Version)).ToList(),
        page.Page,
        page.PageSize,
        page.TotalCount);
}
