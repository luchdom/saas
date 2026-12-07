namespace SaaS.Modules.Staff.Data.Entities;

public sealed class StaffEntity
{
    public Guid TenantId { get; set; }
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string AvatarColor { get; set; } = StaffRules.DefaultAvatarColor;
    public string? Title { get; set; }
    public bool IsActive { get; set; } = true;
    public long Version { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
