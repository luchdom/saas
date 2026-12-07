namespace SaaS.Modules.Customers;

public sealed record CustomerPickerResponse(Guid Id, string FullName, string? Email, string AvatarColor, string Tag)
{
    internal static CustomerPickerResponse FromModel(CustomerPickerEntry customer) =>
        new(customer.Id, customer.FullName, customer.Email, customer.AvatarColor, customer.Tag);
}
