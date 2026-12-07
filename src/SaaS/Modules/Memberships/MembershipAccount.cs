using SaaS.Infrastructure.Authentication;

namespace SaaS.Modules.Memberships;

public sealed record MembershipAccount(
    string UserId,
    string Email,
    string DisplayName,
    PlatformRole? PlatformRole,
    bool CanSignIn,
    bool EmailConfirmed = false);
