using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Staff.Data.Configurations;
using SaaS.Modules.Staff.Data.Entities;

namespace SaaS.Modules.Staff.Data;

public sealed class StaffDbContext(DbContextOptions<StaffDbContext> options) : DbContext(options)
{
    public DbSet<StaffEntity> StaffProfiles => Set<StaffEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new StaffEntityConfiguration());
    }
}
