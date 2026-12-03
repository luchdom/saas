using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tenants.GetTenant;

public sealed class GetTenantHandler(
    ITenantRepository repository,
    ITenantContextResolver tenantContextResolver) : IRequestHandler<GetTenantQuery, Result<Tenant>>
{
    public async Task<Result<Tenant>> Handle(GetTenantQuery request, CancellationToken cancellationToken)
    {
        var resolutionResult = await tenantContextResolver.ResolveBySlugAsync(request.Slug, cancellationToken);
        if (!resolutionResult.IsSuccess)
        {
            return resolutionResult.Status switch
            {
                ResultStatus.Invalid => Result<Tenant>.Invalid(resolutionResult.ValidationErrors),
                ResultStatus.NotFound => Result<Tenant>.NotFound(),
                ResultStatus.Forbidden => Result<Tenant>.Forbidden(),
                _ => Result<Tenant>.Error()
            };
        }

        var tenant = await repository.GetByIdAsync(resolutionResult.Value.TenantId, cancellationToken);
        if (tenant is null)
        {
            return Result<Tenant>.NotFound();
        }

        return Result<Tenant>.Success(tenant);
    }
}
