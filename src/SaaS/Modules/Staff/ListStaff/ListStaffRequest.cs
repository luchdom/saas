namespace SaaS.Modules.Staff.ListStaff;

public sealed record ListStaffRequest
{
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 24;
    public override string ToString() => nameof(ListStaffRequest);
}
