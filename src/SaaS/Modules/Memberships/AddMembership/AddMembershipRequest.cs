namespace SaaS.Modules.Memberships.AddMembership;

public sealed record AddMembershipRequest
{
    public Guid TenantId { get; init; }

    public string Email { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public string? Reason { get; init; }

    public override string ToString() => GetType().ToString();
}
