using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Tenants.Data.Mappers;

namespace SaaS.Modules.Tenants.Data.Repositories;

public sealed class PosShopReader(TenantsDbContext dbContext) : IPosShopReader
{
    public async Task<PosShop?> GetAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.PosShops.AsNoTracking()
            .SingleOrDefaultAsync(shop => shop.TenantId == tenantId, cancellationToken);
        return entity is null ? null : PosShopDataMapper.ToModel(entity);
    }
}
