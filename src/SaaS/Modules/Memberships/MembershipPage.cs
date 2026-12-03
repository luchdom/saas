namespace SaaS.Modules.Memberships;

public sealed record MembershipPage(
    IReadOnlyList<Membership> Items,
    int Page,
    int PageSize,
    int TotalCount);
