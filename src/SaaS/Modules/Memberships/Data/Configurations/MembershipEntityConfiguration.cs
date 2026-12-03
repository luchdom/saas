using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Modules.Memberships.Data.Entities;

namespace SaaS.Modules.Memberships.Data.Configurations;

public sealed class MembershipEntityConfiguration : IEntityTypeConfiguration<MembershipEntity>
{
    public void Configure(EntityTypeBuilder<MembershipEntity> builder)
    {
        builder.ToTable("tenant_memberships");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.UserId).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Role).HasMaxLength(50).IsRequired();
        builder.Property(item => item.Status).HasMaxLength(20).IsRequired();
        builder.Property(item => item.CreatedAtUtc).IsRequired();
        builder.Property(item => item.UpdatedAtUtc).IsRequired();
        builder.Property(item => item.Version).IsConcurrencyToken();
        builder.HasIndex(item => new { item.TenantId, item.UserId }).IsUnique();
        builder.HasIndex(item => new { item.TenantId, item.Status, item.Role });
    }
}
