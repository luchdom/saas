namespace SaaS.Modules.Staff;

public sealed record StaffPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
