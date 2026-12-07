using System.Linq.Expressions;
using SaaS.Modules.Staff.Data.Entities;

namespace SaaS.Modules.Staff.Data.Mappers;

internal static class StaffDataMapper
{
    public static readonly Expression<Func<StaffEntity, StaffProfile>> Profile = staff =>
        new(staff.Id, staff.FullName, staff.Email, staff.Phone, staff.AvatarColor, staff.Title, staff.Version);

    public static readonly Expression<Func<StaffEntity, StaffPickerEntry>> PickerEntry = staff =>
        new(staff.Id, staff.FullName, staff.Title, staff.AvatarColor);

    public static StaffProfile ToModel(StaffEntity staff) =>
        new(staff.Id, staff.FullName, staff.Email, staff.Phone, staff.AvatarColor, staff.Title, staff.Version);

    public static StaffDetails ToDetails(StaffEntity staff) =>
        new(staff.FullName, staff.Email, staff.Phone, staff.AvatarColor, staff.Title);

    public static void Apply(StaffEntity staff, StaffDetails details)
    {
        staff.FullName = details.FullName!;
        staff.Email = details.Email;
        staff.Phone = details.Phone;
        staff.AvatarColor = details.AvatarColor!;
        staff.Title = details.Title;
    }
}
