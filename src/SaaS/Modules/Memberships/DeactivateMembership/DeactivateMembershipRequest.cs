namespace SaaS.Modules.Memberships.DeactivateMembership;

public sealed record DeactivateMembershipRequest
{
    public Guid TenantId { get; init; }

    public Guid MembershipId { get; init; }

    public long ExpectedVersion { get; init; }

    public string? Reason { get; init; }

    public override string ToString() => GetType().ToString();
}
