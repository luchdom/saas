using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Modules.Catalog.Data.Entities;

namespace SaaS.Modules.Catalog.Data.Configurations;

public sealed class CatalogItemEntityConfiguration : IEntityTypeConfiguration<CatalogItemEntity>
{
    public void Configure(EntityTypeBuilder<CatalogItemEntity> builder)
    {
        builder.ToTable("catalog_items", table =>
        {
            table.HasCheckConstraint("CK_catalog_items_type", "type IN ('Product', 'Service', 'Contract', 'GiftCard')");
            table.HasCheckConstraint("CK_catalog_items_display_amount", "display_amount IS NULL OR (display_amount >= 0 AND display_amount <= 1000000)");
            table.HasCheckConstraint("CK_catalog_items_name", "char_length(name) BETWEEN 1 AND 160 AND name !~ '(^[[:space:]]|[[:space:]]$)'");
            table.HasCheckConstraint("CK_catalog_items_currency", "currency ~ '^[A-Z]{3}$'");
            table.HasCheckConstraint("CK_catalog_items_description", "description IS NULL OR (char_length(description) BETWEEN 1 AND 1000 AND description !~ '(^[[:space:]]|[[:space:]]$)')");
            table.HasCheckConstraint("CK_catalog_items_image_url", "image_url IS NULL OR (char_length(image_url) BETWEEN 1 AND 2048 AND image_url !~ '(^[[:space:]]|[[:space:]]$)')");
            table.HasCheckConstraint("CK_catalog_items_metadata", "metadata IS NULL OR (char_length(metadata) BETWEEN 1 AND 500 AND metadata !~ '(^[[:space:]]|[[:space:]]$)')");
            table.HasCheckConstraint("CK_catalog_items_stock_quantity", "stock_quantity IS NULL OR stock_quantity >= 0");
            table.HasCheckConstraint("CK_catalog_items_duration_minutes", "duration_minutes IS NULL OR duration_minutes > 0");
            table.HasCheckConstraint("CK_catalog_items_managed_tax_price",
                "tax_rate_id IS NULL OR (currency = 'BRL' AND type IN ('Product', 'Service') AND display_amount IS NOT NULL)");
        });
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id");
        builder.HasIndex(item => new { item.TenantId, item.IsActive, item.Type, item.Id });
        builder.Property(item => item.TenantId).HasColumnName("tenant_id").IsRequired();
        builder.Property(item => item.Type).HasColumnName("type").HasMaxLength(24).IsRequired();
        builder.Property(item => item.Name).HasColumnName("name").HasMaxLength(160).IsRequired();
        builder.Property(item => item.Description).HasColumnName("description").HasMaxLength(1000);
        builder.Property(item => item.DisplayAmount).HasColumnName("display_amount").HasPrecision(18, 2);
        builder.Property(item => item.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        builder.Property(item => item.ImageUrl).HasColumnName("image_url").HasMaxLength(2048);
        builder.Property(item => item.Metadata).HasColumnName("metadata").HasMaxLength(500);
        builder.Property(item => item.IsAvailable).HasColumnName("is_available");
        builder.Property(item => item.IsActive).HasColumnName("is_active");
        builder.Property(item => item.SearchText).HasColumnName("search_text").HasMaxLength(1800).IsRequired();
        builder.Property(item => item.SearchName).HasColumnName("search_name").HasMaxLength(160).IsRequired();
        builder.Property(item => item.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(item => item.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();
        builder.Property(item => item.TaxRateId).HasColumnName("tax_rate_id");
        builder.Property(item => item.Brand).HasColumnName("brand").HasMaxLength(160);
        builder.Property(item => item.StockQuantity).HasColumnName("stock_quantity");
        builder.Property(item => item.DurationMinutes).HasColumnName("duration_minutes");
        builder.Property(item => item.Icon).HasColumnName("icon").HasMaxLength(20);
        builder.Property(item => item.TileColor).HasColumnName("tile_color").HasMaxLength(7);
        builder.Property(item => item.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();
        builder.HasOne(item => item.TaxRate)
            .WithMany()
            .HasForeignKey(item => new { item.TenantId, item.TaxRateId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
