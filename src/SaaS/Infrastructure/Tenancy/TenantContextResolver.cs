using Ardalis.Result;
using SaaS.Modules.Tenants;

namespace SaaS.Infrastructure.Tenancy;

public sealed class TenantContextResolver(ITenantRepository repository) : ITenantContextResolver
{
    public async Task<Result<TenantContext>> ResolveBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return Result<TenantContext>.Invalid(new ValidationError
            {
                Identifier = "slug",
                ErrorMessage = TenantErrors.MissingSlug
            });
        }

        var tenant = await repository.GetBySlugAsync(slug, cancellationToken);
        if (tenant is null)
        {
            return Result<TenantContext>.NotFound();
        }

        if (tenant.Status is not TenantStatus.Active)
        {
            return Result<TenantContext>.Forbidden();
        }

        return Result<TenantContext>.Success(new TenantContext(
            tenant.Id,
            tenant.Slug,
            TenantResolutionSource.Route));
    }
}
