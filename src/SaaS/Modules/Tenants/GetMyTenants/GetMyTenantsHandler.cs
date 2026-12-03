using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;

namespace SaaS.Modules.Tenants.GetMyTenants;

public sealed class GetMyTenantsHandler(
    IPlatformAccessAccessor platformAccessAccessor,
    ITenantRepository tenantRepository,
    IMembershipRepository membershipRepository)
    : IRequestHandler<GetMyTenantsQuery, Result<IReadOnlyList<MyTenantMembership>>>
{
    public async Task<Result<IReadOnlyList<MyTenantMembership>>> Handle(
        GetMyTenantsQuery request,
        CancellationToken cancellationToken)
    {
        var platformAccess = platformAccessAccessor.Current;
        if (platformAccess is null)
        {
            return Result<IReadOnlyList<MyTenantMembership>>.Unauthorized();
        }

        var memberships = await membershipRepository.ListForUserAsync(
            platformAccess.EffectiveUserId, cancellationToken);
        var results = new List<MyTenantMembership>(memberships.Count);
        foreach (var membership in memberships)
        {
            var tenant = await tenantRepository.GetByIdAsync(membership.TenantId, cancellationToken);
            if (tenant is not null)
            {
                results.Add(new MyTenantMembership(membership, tenant));
            }
        }

        return Result<IReadOnlyList<MyTenantMembership>>.Success(results);
    }
}
