namespace SaaS.Modules.Memberships;

public sealed record AddMembershipMutation(
    Guid TenantId,
    string Email,
    MembershipRole Role,
    string? Reason,
    MembershipActor Actor);
