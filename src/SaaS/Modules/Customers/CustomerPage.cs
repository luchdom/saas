namespace SaaS.Modules.Customers;

internal sealed record CustomerPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
