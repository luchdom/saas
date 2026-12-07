using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Catalog.Data.Configurations;
using SaaS.Modules.Catalog.Data.Entities;

namespace SaaS.Modules.Catalog.Data;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<CatalogItemEntity> CatalogItems => Set<CatalogItemEntity>();
    public DbSet<CatalogTaxRateEntity> TaxRates => Set<CatalogTaxRateEntity>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new CatalogItemEntityConfiguration());
        modelBuilder.ApplyConfiguration(new CatalogTaxRateEntityConfiguration());
    }
}
