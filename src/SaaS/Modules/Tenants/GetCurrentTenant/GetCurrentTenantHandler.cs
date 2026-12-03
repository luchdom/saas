using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tenants.GetCurrentTenant;

public sealed class GetCurrentTenantHandler(
    ITenantAccessService tenantAccessService) : IRequestHandler<GetCurrentTenantQuery, Result<TenantAccessContext>>
{
    public Task<Result<TenantAccessContext>> Handle(GetCurrentTenantQuery request, CancellationToken cancellationToken)
    {
        return tenantAccessService.GetRequiredAsync(TenantAccessRequirement.Read, cancellationToken);
    }
}
