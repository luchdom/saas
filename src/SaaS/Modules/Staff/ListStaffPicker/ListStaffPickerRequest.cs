namespace SaaS.Modules.Staff.ListStaffPicker;

public sealed record ListStaffPickerRequest
{
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 24;
    public override string ToString() => nameof(ListStaffPickerRequest);
}
