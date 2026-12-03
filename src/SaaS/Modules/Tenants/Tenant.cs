namespace SaaS.Modules.Tenants;

public sealed record Tenant(
    Guid Id,
    string Name,
    string Slug,
    TenantStatus Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
