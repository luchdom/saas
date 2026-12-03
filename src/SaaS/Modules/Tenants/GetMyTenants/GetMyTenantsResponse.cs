namespace SaaS.Modules.Tenants.GetMyTenants;

public sealed record GetMyTenantsResponse(
    Guid TenantId,
    string Name,
    string Slug,
    string Status,
    string Role,
    DateTime CreatedAtUtc)
{
    public static IReadOnlyList<GetMyTenantsResponse> FromItems(IReadOnlyList<MyTenantMembership> items)
    {
        return items.Select(item => new GetMyTenantsResponse(
            item.Tenant.Id,
            item.Tenant.Name,
            item.Tenant.Slug,
            item.Tenant.Status.ToString(),
            item.Membership.Role.ToString(),
            item.Membership.CreatedAtUtc)).ToList();
    }
}
