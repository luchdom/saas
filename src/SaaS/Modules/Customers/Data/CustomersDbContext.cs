using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Customers.Data.Configurations;
using SaaS.Modules.Customers.Data.Entities;

namespace SaaS.Modules.Customers.Data;

public sealed class CustomersDbContext(DbContextOptions<CustomersDbContext> options) : DbContext(options)
{
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new CustomerEntityConfiguration());
    }
}
