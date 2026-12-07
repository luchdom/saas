namespace SaaS.Modules.Customers.ListCustomerPicker;

public sealed record ListCustomerPickerResponse(IReadOnlyList<CustomerPickerResponse> Items, CustomerPaginationResponse Pagination)
{
    internal static ListCustomerPickerResponse FromPage(CustomerPage<CustomerPickerEntry> page) =>
        new(page.Items.Select(CustomerPickerResponse.FromModel).ToArray(), CustomerPaginationResponse.FromPage(page));
}
