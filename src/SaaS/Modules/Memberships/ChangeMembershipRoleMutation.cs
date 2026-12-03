namespace SaaS.Modules.Memberships;

public sealed record ChangeMembershipRoleMutation(
    Guid TenantId,
    Guid MembershipId,
    MembershipRole Role,
    long ExpectedVersion,
    string? Reason,
    MembershipActor Actor);
