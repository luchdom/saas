using Ardalis.Result;

namespace SaaS.Infrastructure.Tenancy;

public interface ITenantContextResolver
{
    Task<Result<TenantContext>> ResolveBySlugAsync(string slug, CancellationToken cancellationToken);
}
