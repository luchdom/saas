namespace SaaS.Modules.Auth.GetAssistedAccessStatus;

public sealed record GetAssistedAccessStatusResponse(
    Guid SessionId,
    string Status,
    AssistedAccessIdentityResponse Actor,
    AssistedAccessEffectiveIdentityResponse Effective,
    AssistedAccessTenantResponse Tenant,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    bool CanExit);
