using SaaS.Modules.Memberships;

namespace SaaS.Modules.Tenants.GetMyTenants;

public sealed record MyTenantMembership(Membership Membership, Tenant Tenant);
