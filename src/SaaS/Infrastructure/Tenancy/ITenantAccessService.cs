using Ardalis.Result;

namespace SaaS.Infrastructure.Tenancy;

public interface ITenantAccessService
{
    Task<Result<TenantAccessContext>> GetRequiredAsync(TenantAccessRequirement requirement, CancellationToken cancellationToken);
}
