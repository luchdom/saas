namespace SaaS.Modules.Memberships.ChangeMembershipRole;

public sealed record ChangeMembershipRoleResponse(
    Guid Id,
    Guid TenantId,
    string UserId,
    string Role,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    long Version)
{
    public static ChangeMembershipRoleResponse FromMembership(Membership membership) => new(
        membership.Id,
        membership.TenantId,
        membership.UserId,
        membership.Role.ToString(),
        membership.Status.ToString(),
        membership.CreatedAtUtc,
        membership.UpdatedAtUtc,
        membership.Version);
}
