namespace SaaS.Infrastructure.Tenancy;

public sealed record TenantContext(
    Guid TenantId,
    string TenantSlug,
    TenantResolutionSource ResolutionSource);
