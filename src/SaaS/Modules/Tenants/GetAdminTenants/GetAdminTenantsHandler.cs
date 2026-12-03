using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Authentication;

namespace SaaS.Modules.Tenants.GetAdminTenants;

public sealed class GetAdminTenantsHandler(
    IPlatformAccessAccessor platformAccessAccessor,
    IPlatformAuthorizationService platformAuthorizationService,
    ITenantRepository tenantRepository) : IRequestHandler<GetAdminTenantsQuery, Result<IReadOnlyList<Tenant>>>
{
    public async Task<Result<IReadOnlyList<Tenant>>> Handle(GetAdminTenantsQuery request, CancellationToken cancellationToken)
    {
        var platformAccess = platformAccessAccessor.Current;
        if (platformAccess is null)
        {
            return Result<IReadOnlyList<Tenant>>.Unauthorized();
        }

        if (!platformAuthorizationService.HasAccess(platformAccess.Role, PlatformAccessRequirement.ReadTenantData))
        {
            return Result<IReadOnlyList<Tenant>>.Forbidden();
        }

        var tenants = await tenantRepository.ListAsync(cancellationToken);
        return Result<IReadOnlyList<Tenant>>.Success(tenants);
    }
}
