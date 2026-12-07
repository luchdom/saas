namespace SaaS.Modules.Customers.ListCustomers;

public sealed record ListCustomersRequest : CustomerSearchRequest
{
    public override string ToString() => GetType().ToString();
}
