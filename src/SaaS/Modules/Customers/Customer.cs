namespace SaaS.Modules.Customers;

internal sealed record Customer(Guid Id, CustomerDetails Details, long Version)
{
    public override string ToString() => GetType().ToString();
}
