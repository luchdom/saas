using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Memberships.Data.Configurations;
using SaaS.Modules.Memberships.Data.Entities;

namespace SaaS.Modules.Memberships.Data;

public sealed class MembershipsDbContext(DbContextOptions<MembershipsDbContext> options) : DbContext(options)
{
    public DbSet<MembershipEntity> Memberships => Set<MembershipEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new MembershipEntityConfiguration());
    }
}
