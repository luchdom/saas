namespace SaaS.Modules.Customers.ListCustomers;

public sealed record ListCustomersResponse(IReadOnlyList<CustomerResponse> Items, CustomerPaginationResponse Pagination)
{
    internal static ListCustomersResponse FromPage(CustomerPage<Customer> page) =>
        new(page.Items.Select(CustomerResponse.FromModel).ToArray(), CustomerPaginationResponse.FromPage(page));
}
