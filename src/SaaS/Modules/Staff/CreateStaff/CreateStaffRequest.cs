namespace SaaS.Modules.Staff.CreateStaff;

public sealed record CreateStaffRequest
{
    public Guid RequestId { get; init; }
    public string? FullName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? AvatarColor { get; init; }
    public string? Title { get; init; }
    public override string ToString() => nameof(CreateStaffRequest);
}
