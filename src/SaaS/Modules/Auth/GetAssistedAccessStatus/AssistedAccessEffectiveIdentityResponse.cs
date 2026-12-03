namespace SaaS.Modules.Auth.GetAssistedAccessStatus;

public sealed record AssistedAccessEffectiveIdentityResponse(
    string UserId,
    string DisplayName,
    string PlatformRole,
    string TenantRole);
