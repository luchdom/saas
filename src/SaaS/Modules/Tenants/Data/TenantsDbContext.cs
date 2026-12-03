using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Tenants.Data.Configurations;
using SaaS.Modules.Tenants.Data.Entities;

namespace SaaS.Modules.Tenants.Data;

public sealed class TenantsDbContext(DbContextOptions<TenantsDbContext> options) : DbContext(options)
{
    public DbSet<TenantEntity> Tenants => Set<TenantEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new TenantEntityConfiguration());
    }
}
