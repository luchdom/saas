namespace SaaS.Modules.Memberships.AddMembership;

public sealed record AddMembershipResponse(
    Guid Id,
    Guid TenantId,
    string UserId,
    string Role,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    long Version)
{
    public static AddMembershipResponse FromMembership(Membership membership) => new(
        membership.Id,
        membership.TenantId,
        membership.UserId,
        membership.Role.ToString(),
        membership.Status.ToString(),
        membership.CreatedAtUtc,
        membership.UpdatedAtUtc,
        membership.Version);
}
