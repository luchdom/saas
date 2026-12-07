namespace SaaS.Modules.Customers.UpdateCustomer;

public sealed record UpdateCustomerRequest : CustomerDetailsRequest
{
    public long ExpectedVersion { get; init; }
    public override string ToString() => GetType().ToString();
}
