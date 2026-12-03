namespace SaaS.Modules.Memberships.Data.Entities;

public sealed class MembershipEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Role { get; set; } = MembershipRole.Member.ToString();
    public string Status { get; set; } = MembershipStatus.Active.ToString();
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public long Version { get; set; } = 1;
}
