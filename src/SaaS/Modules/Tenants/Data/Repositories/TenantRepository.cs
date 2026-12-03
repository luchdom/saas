using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Memberships;
using SaaS.Modules.Tenants.Data.Mappers;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Tenants.Data.Repositories;

public sealed class TenantRepository(TenantsDbContext dbContext) : ITenantRepository, IMembershipTenantReader
{
    public async Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Tenants
            .AsNoTracking()
            .SingleOrDefaultAsync(tenant => tenant.Id == tenantId, cancellationToken);

        return entity is null ? null : TenantDataMapper.ToModel(entity);
    }

    public async Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Tenants
            .AsNoTracking()
            .SingleOrDefaultAsync(
                tenant => tenant.Slug == slug,
                cancellationToken);

        return entity is null ? null : TenantDataMapper.ToModel(entity);
    }

    public async Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await dbContext.Tenants
            .AsNoTracking()
            .OrderBy(tenant => tenant.Name)
            .ToListAsync(cancellationToken);

        return entities.Select(TenantDataMapper.ToModel).ToList();
    }

    public async Task<MembershipTenant?> GetAsync(
        Guid tenantId,
        SharedRelationalTransaction transaction,
        bool lockForShare,
        CancellationToken cancellationToken)
    {
        await dbContext.EnlistAsync(transaction, cancellationToken);
        var entity = lockForShare
            ? await dbContext.Tenants.FromSqlInterpolated(
                    $"SELECT * FROM tenants WHERE \"Id\" = {tenantId} FOR SHARE")
                .AsNoTracking()
                .SingleOrDefaultAsync(cancellationToken)
            : await dbContext.Tenants.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == tenantId, cancellationToken);
        return entity is null
            ? null
            : new MembershipTenant(entity.Id, string.Equals(entity.Status, TenantStatus.Active.ToString(), StringComparison.Ordinal));
    }
}
