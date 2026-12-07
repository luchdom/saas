namespace SaaS.Modules.Staff.ListStaff;

public sealed record ListStaffResponse(IReadOnlyList<StaffProfileResponse> Items, StaffPaginationResponse Pagination)
{
    internal static ListStaffResponse FromPage(StaffPage<StaffProfile> page) => new(
        page.Items.Select(StaffProfileResponse.FromProfile).ToArray(),
        new(page.Page, page.PageSize, page.TotalCount));
}
