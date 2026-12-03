namespace SaaS.Modules.Memberships;

public enum MembershipRole
{
    Owner = 1,
    Admin = 2,
    Member = 3
}

public enum MembershipStatus
{
    Active = 1,
    Inactive = 2
}

public sealed record Membership(
    Guid Id,
    Guid TenantId,
    string UserId,
    MembershipRole Role,
    MembershipStatus Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    long Version);
