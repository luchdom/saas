using Ardalis.Result;

namespace SaaS.Infrastructure.Tenancy;

public interface ITenantContextAccessor
{
    Result<Guid> GetRequiredTenantId();
}
