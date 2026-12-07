using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Modules.Tenants.Data.Entities;

namespace SaaS.Modules.Tenants.Data.Configurations;

public sealed class PosShopEntityConfiguration : IEntityTypeConfiguration<PosShopEntity>
{
    public void Configure(EntityTypeBuilder<PosShopEntity> builder)
    {
        builder.ToTable("pos_shops");
        builder.HasKey(shop => shop.TenantId);
        builder.Property(shop => shop.TenantId).ValueGeneratedNever();
        builder.HasOne<TenantEntity>().WithOne().HasForeignKey<PosShopEntity>(shop => shop.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(shop => shop.LocationId).IsUnique();
        builder.HasIndex(shop => shop.RegisterId).IsUnique();
        builder.Property(shop => shop.LocationName).HasMaxLength(100).IsRequired();
        builder.Property(shop => shop.RegisterName).HasMaxLength(100).IsRequired();
        builder.Property(shop => shop.InitialOwnerUserId).HasMaxLength(100).IsRequired();
    }
}
