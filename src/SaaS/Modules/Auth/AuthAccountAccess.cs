using SaaS.Infrastructure.Authentication;

namespace SaaS.Modules.Auth;

public sealed record AuthAccountAccess(AuthUser User, PlatformRole? PlatformRole);
