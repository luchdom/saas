using SaaS.Modules.Customers.Data.Entities;

namespace SaaS.Modules.Customers.Data.Mappers;

internal static class CustomerDataMapper
{
    internal static Customer ToModel(CustomerEntity entity) => new(entity.Id, Details(entity), entity.Version);

    internal static CustomerDetails Details(CustomerEntity entity) =>
        new(entity.FullName, entity.Email, entity.Phone, entity.AvatarColor, entity.Tag);

    internal static void Apply(CustomerEntity entity, CustomerDetails details)
    {
        entity.FullName = details.FullName;
        entity.Email = details.Email;
        entity.Phone = details.Phone;
        entity.PhoneDigits = CustomerProfileRules.PhoneDigits(details.Phone);
        entity.AvatarColor = details.AvatarColor;
        entity.Tag = details.Tag;
    }
}
