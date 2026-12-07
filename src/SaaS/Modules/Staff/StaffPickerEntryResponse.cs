namespace SaaS.Modules.Staff;

public sealed record StaffPickerEntryResponse(Guid Id, string FullName, string? Title, string AvatarColor)
{
    public override string ToString() => nameof(StaffPickerEntryResponse);

    internal static StaffPickerEntryResponse FromEntry(StaffPickerEntry profile) =>
        new(profile.Id, profile.FullName, profile.Title, profile.AvatarColor);
}
