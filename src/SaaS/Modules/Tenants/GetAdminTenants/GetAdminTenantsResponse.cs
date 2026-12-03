namespace SaaS.Modules.Tenants.GetAdminTenants;

public sealed record GetAdminTenantsResponse(
    Guid TenantId,
    string Name,
    string Slug,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static IReadOnlyList<GetAdminTenantsResponse> FromItems(IReadOnlyList<Tenant> items)
    {
        return items.Select(item => new GetAdminTenantsResponse(
            item.Id,
            item.Name,
            item.Slug,
            item.Status.ToString(),
            item.CreatedAtUtc,
            item.UpdatedAtUtc)).ToList();
    }
}
