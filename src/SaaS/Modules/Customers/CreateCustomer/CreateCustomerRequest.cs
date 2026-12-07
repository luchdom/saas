namespace SaaS.Modules.Customers.CreateCustomer;

public sealed record CreateCustomerRequest : CustomerDetailsRequest
{
    public Guid RequestId { get; init; }
    public override string ToString() => GetType().ToString();
}
