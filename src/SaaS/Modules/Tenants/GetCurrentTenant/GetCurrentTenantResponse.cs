using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tenants.GetCurrentTenant;

public sealed record GetCurrentTenantResponse(
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    string TenantStatus,
    string UserId,
    string PlatformRole,
    string? TenantRole,
    string ResolutionSource)
{
    public static GetCurrentTenantResponse FromContext(TenantAccessContext context)
    {
        return new GetCurrentTenantResponse(
            context.TenantId,
            context.TenantName,
            context.TenantSlug,
            context.TenantStatus.ToString(),
            context.UserId,
            context.PlatformRole.ToString(),
            context.TenantRole?.ToString(),
            context.ResolutionSource.ToString());
    }
}
