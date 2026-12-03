using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Billing.Data.Configurations;
using SaaS.Modules.Billing.Data.Entities;

namespace SaaS.Modules.Billing.Data;

public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options) : DbContext(options)
{
    public DbSet<TenantSubscriptionEntity> TenantSubscriptions => Set<TenantSubscriptionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new TenantSubscriptionEntityConfiguration());
    }
}
