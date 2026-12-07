namespace SaaS.Modules.Staff;

public sealed record StaffProfileResponse(Guid Id, string FullName, string? Email, string? Phone,
    string AvatarColor, string? Title, long Version)
{
    public override string ToString() => nameof(StaffProfileResponse);

    internal static StaffProfileResponse FromProfile(StaffProfile profile) =>
        new(profile.Id, profile.FullName, profile.Email, profile.Phone, profile.AvatarColor, profile.Title, profile.Version);
}
