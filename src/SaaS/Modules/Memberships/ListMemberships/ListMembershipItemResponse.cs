namespace SaaS.Modules.Memberships.ListMemberships;

public sealed record ListMembershipItemResponse(
    Guid MembershipId,
    string UserId,
    string? Email,
    string DisplayName,
    string Role,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    long Version);
