namespace SaaS.Modules.Customers;

public sealed record CustomerPaginationResponse(int Page, int PageSize, int TotalCount)
{
    internal static CustomerPaginationResponse FromPage<T>(CustomerPage<T> page) => new(page.Page, page.PageSize, page.TotalCount);
}
