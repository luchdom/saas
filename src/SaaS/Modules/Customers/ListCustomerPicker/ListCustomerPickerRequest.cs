namespace SaaS.Modules.Customers.ListCustomerPicker;

public sealed record ListCustomerPickerRequest : CustomerSearchRequest
{
    public override string ToString() => GetType().ToString();
}
