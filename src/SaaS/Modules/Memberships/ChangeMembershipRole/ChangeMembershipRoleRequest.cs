namespace SaaS.Modules.Memberships.ChangeMembershipRole;

public sealed record ChangeMembershipRoleRequest
{
    public Guid TenantId { get; init; }

    public Guid MembershipId { get; init; }

    public string Role { get; init; } = string.Empty;

    public long ExpectedVersion { get; init; }

    public string? Reason { get; init; }

    public override string ToString() => GetType().ToString();
}
