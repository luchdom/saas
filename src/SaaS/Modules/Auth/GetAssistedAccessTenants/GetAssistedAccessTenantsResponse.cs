using SaaS.Modules.Tenants;

namespace SaaS.Modules.Auth.GetAssistedAccessTenants;

public sealed record GetAssistedAccessTenantsResponse(Guid TenantId, string Name, string Slug)
{
    public static IReadOnlyList<GetAssistedAccessTenantsResponse> FromItems(IReadOnlyList<Tenant> items) =>
        items.Select(item => new GetAssistedAccessTenantsResponse(item.Id, item.Name, item.Slug)).ToList();
}
