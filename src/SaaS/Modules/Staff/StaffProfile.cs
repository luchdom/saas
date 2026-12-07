namespace SaaS.Modules.Staff;

public sealed record StaffProfile(Guid Id, string FullName, string? Email, string? Phone,
    string AvatarColor, string? Title, long Version)
{
    public override string ToString() => nameof(StaffProfile);
}
