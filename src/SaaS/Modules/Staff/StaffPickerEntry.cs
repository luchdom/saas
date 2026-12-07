namespace SaaS.Modules.Staff;

public sealed record StaffPickerEntry(Guid Id, string FullName, string? Title, string AvatarColor)
{
    public override string ToString() => nameof(StaffPickerEntry);
}
