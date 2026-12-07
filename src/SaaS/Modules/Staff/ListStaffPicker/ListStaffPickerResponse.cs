namespace SaaS.Modules.Staff.ListStaffPicker;

public sealed record ListStaffPickerResponse(IReadOnlyList<StaffPickerEntryResponse> Items, StaffPaginationResponse Pagination)
{
    internal static ListStaffPickerResponse FromPage(StaffPage<StaffPickerEntry> page) => new(
        page.Items.Select(StaffPickerEntryResponse.FromEntry).ToArray(),
        new(page.Page, page.PageSize, page.TotalCount));
}
