using SaaS.Infrastructure.Authentication;

namespace SaaS.Modules.Memberships;

public sealed record MembershipActor(
    string UserId,
    PlatformRole ClaimedPlatformRole,
    bool IsAssisted,
    Guid SelectedTenantId,
    string CorrelationId);
