using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Tasks.Data.Entities;

namespace SaaS.Modules.Tasks.Data.Configurations;

public sealed class TaskItemEntityConfiguration : IEntityTypeConfiguration<TaskItemEntity>
{
    public void Configure(EntityTypeBuilder<TaskItemEntity> builder)
    {
        builder.ToTable("tasks");

        builder.HasKey(task => task.Id);

        builder.HasIndex(task => new { task.TenantId, task.CreatedAtUtc });

        builder.Property(task => task.TenantId)
            .IsRequired();

        builder.Property(task => task.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(task => task.Description)
            .HasMaxLength(1000);

        builder.Property(task => task.Status)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(task => task.CreatedAtUtc)
            .IsRequired();

        builder.Property(task => task.UpdatedAtUtc)
            .IsRequired();

    }
}
