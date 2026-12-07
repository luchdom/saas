using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Modules.Catalog.Data.Entities;

namespace SaaS.Modules.Catalog.Data.Configurations;

public sealed class CatalogTaxRateEntityConfiguration : IEntityTypeConfiguration<CatalogTaxRateEntity>
{
    public void Configure(EntityTypeBuilder<CatalogTaxRateEntity> builder)
    {
        builder.ToTable("catalog_tax_rates", table =>
            table.HasCheckConstraint("CK_catalog_tax_rates_rate", "rate BETWEEN 0 AND 100"));
        builder.HasKey(taxRate => new { taxRate.TenantId, taxRate.Id });
        builder.HasIndex(taxRate => new { taxRate.TenantId, taxRate.NormalizedName }).IsUnique();
        builder.Property(taxRate => taxRate.TenantId).HasColumnName("tenant_id");
        builder.Property(taxRate => taxRate.Id).HasColumnName("id");
        builder.Property(taxRate => taxRate.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
        builder.Property(taxRate => taxRate.NormalizedName).HasColumnName("normalized_name").HasMaxLength(80).IsRequired();
        builder.Property(taxRate => taxRate.Rate).HasColumnName("rate").HasPrecision(7, 4);
    }
}
