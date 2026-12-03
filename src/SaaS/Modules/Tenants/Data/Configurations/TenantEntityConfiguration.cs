using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Modules.Tenants.Data.Entities;

namespace SaaS.Modules.Tenants.Data.Configurations;

public sealed class TenantEntityConfiguration : IEntityTypeConfiguration<TenantEntity>
{
    public void Configure(EntityTypeBuilder<TenantEntity> builder)
    {
        builder.ToTable("tenants");

        builder.HasKey(tenant => tenant.Id);

        builder.Property(tenant => tenant.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(tenant => tenant.Slug)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(tenant => tenant.Status)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(tenant => tenant.CreatedAtUtc)
            .IsRequired();

        builder.Property(tenant => tenant.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(tenant => tenant.Slug)
            .IsUnique();

    }
}
