using SaaS.Modules.Tenants.Data.Entities;

namespace SaaS.Modules.Tenants.Data.Mappers;

public static class TenantDataMapper
{
    public static Tenant ToModel(TenantEntity entity)
    {
        return new Tenant(
            entity.Id,
            entity.Name,
            entity.Slug,
            Enum.TryParse<TenantStatus>(entity.Status, true, out var status) && Enum.IsDefined(status)
                ? status
                : TenantStatus.Inactive,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc);
    }

}
