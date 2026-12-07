namespace SaaS.Modules.Customers;

public sealed record CustomerResponse(Guid Id, string FullName, string? Email, string? Phone, string AvatarColor, string Tag, long Version)
{
    internal static CustomerResponse FromModel(Customer customer) => new(customer.Id, customer.Details.FullName,
        customer.Details.Email, customer.Details.Phone, customer.Details.AvatarColor, customer.Details.Tag, customer.Version);
}
