namespace SaaS.Modules.Memberships;

public sealed record DeactivateMembershipMutation(
    Guid TenantId,
    Guid MembershipId,
    long ExpectedVersion,
    string? Reason,
    MembershipActor Actor);
