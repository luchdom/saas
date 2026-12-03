namespace SaaS.Infrastructure.Tenancy;

public interface ICurrentTenantAccessor
{
    TenantContext? Current { get; }

    void SetCurrent(TenantContext context);
}

public sealed class CurrentTenantAccessor : ICurrentTenantAccessor
{
    public TenantContext? Current { get; private set; }

    public void SetCurrent(TenantContext context)
    {
        Current = context;
    }
}
