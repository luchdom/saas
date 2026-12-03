using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Tasks.Data.Configurations;
using SaaS.Modules.Tasks.Data.Entities;

namespace SaaS.Modules.Tasks.Data;

public sealed class TasksDbContext(DbContextOptions<TasksDbContext> options) : DbContext(options)
{
    public DbSet<TaskItemEntity> TaskItems => Set<TaskItemEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new TaskItemEntityConfiguration());
    }
}
