namespace SaaS.Modules.Memberships.DeactivateMembership;

public sealed record DeactivateMembershipResponse(
    Guid Id,
    Guid TenantId,
    string UserId,
    string Role,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    long Version)
{
    public static DeactivateMembershipResponse FromMembership(Membership membership) => new(
        membership.Id,
        membership.TenantId,
        membership.UserId,
        membership.Role.ToString(),
        membership.Status.ToString(),
        membership.CreatedAtUtc,
        membership.UpdatedAtUtc,
        membership.Version);
}
