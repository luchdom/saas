namespace SaaS.Modules.Staff;

public sealed record StaffDetails(string? FullName, string? Email, string? Phone, string? AvatarColor, string? Title)
{
    public override string ToString() => nameof(StaffDetails);
}
