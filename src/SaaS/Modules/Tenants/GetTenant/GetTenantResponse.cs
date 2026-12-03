namespace SaaS.Modules.Tenants.GetTenant;

public sealed record GetTenantResponse(
    Guid Id,
    string Name,
    string Slug,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static GetTenantResponse FromTenant(Tenant tenant)
    {
        return new GetTenantResponse(
            tenant.Id,
            tenant.Name,
            tenant.Slug,
            tenant.Status.ToString(),
            tenant.CreatedAtUtc,
            tenant.UpdatedAtUtc);
    }
}
