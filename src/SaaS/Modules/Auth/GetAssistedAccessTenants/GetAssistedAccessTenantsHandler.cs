using Ardalis.Result;
using MediatR;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Auth.GetAssistedAccessTenants;

public sealed class GetAssistedAccessTenantsHandler(
    IAssistedAccessService assistedAccessService,
    ITenantRepository tenantRepository)
    : IRequestHandler<GetAssistedAccessTenantsQuery, Result<IReadOnlyList<Tenant>>>
{
    public async Task<Result<IReadOnlyList<Tenant>>> Handle(
        GetAssistedAccessTenantsQuery request,
        CancellationToken cancellationToken)
    {
        var actor = await assistedAccessService.ValidateActorAsync(cancellationToken);
        if (!actor.IsSuccess)
        {
            return actor.Status is ResultStatus.Unauthorized
                ? Result<IReadOnlyList<Tenant>>.Unauthorized()
                : Result<IReadOnlyList<Tenant>>.Forbidden();
        }

        var tenants = await tenantRepository.ListAsync(cancellationToken);
        return Result<IReadOnlyList<Tenant>>.Success(tenants
            .Where(tenant => tenant.Status is TenantStatus.Active)
            .Take(100)
            .ToList());
    }
}
