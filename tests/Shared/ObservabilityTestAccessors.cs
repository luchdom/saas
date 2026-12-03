using Microsoft.Extensions.DependencyInjection;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Testing;

internal static class ObservabilityTestAccessors
{
    internal static void AddObservabilityTestAccessors(this IServiceCollection services)
    {
        services.AddSingleton<ICurrentUserAccessor>(new StubCurrentUserAccessor());
        services.AddSingleton<ICurrentTenantAccessor>(new StubCurrentTenantAccessor());
    }

    private sealed class StubCurrentUserAccessor : ICurrentUserAccessor
    {
        public string? UserId => null;
        public string? DisplayName => null;
    }

    private sealed class StubCurrentTenantAccessor : ICurrentTenantAccessor
    {
        public TenantContext? Current => null;

        public void SetCurrent(TenantContext context)
        {
        }
    }
}
