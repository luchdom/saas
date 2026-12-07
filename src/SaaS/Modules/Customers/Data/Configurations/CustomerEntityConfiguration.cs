using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Modules.Customers.Data.Entities;

namespace SaaS.Modules.Customers.Data.Configurations;

public sealed class CustomerEntityConfiguration : IEntityTypeConfiguration<CustomerEntity>
{
    public void Configure(EntityTypeBuilder<CustomerEntity> builder)
    {
        builder.ToTable("customers", table =>
        {
            table.HasCheckConstraint("CK_customers_full_name", "length(trim(full_name)) > 0");
            table.HasCheckConstraint("CK_customers_avatar_color", "avatar_color IN ('#db2777', '#2563eb', '#7c3aed', '#16a34a', '#d97706', '#0891b2', '#e11d48', '#4f46e5')");
            table.HasCheckConstraint("CK_customers_tag", "tag IN ('New', 'Regular', 'Member', 'VIP')");
            table.HasCheckConstraint("CK_customers_version", "version >= 1");
        });
        builder.HasKey(customer => new { customer.TenantId, customer.Id });
        builder.HasIndex(customer => new { customer.TenantId, customer.ArchivedAtUtc, customer.FullName, customer.Id });
        builder.Property(customer => customer.TenantId).HasColumnName("tenant_id");
        builder.Property(customer => customer.Id).HasColumnName("id");
        builder.Property(customer => customer.FullName).HasColumnName("full_name").HasMaxLength(CustomerProfileRules.FullNameLimit).IsRequired();
        builder.Property(customer => customer.Email).HasColumnName("email").HasMaxLength(CustomerProfileRules.EmailLimit);
        builder.Property(customer => customer.Phone).HasColumnName("phone").HasMaxLength(CustomerProfileRules.PhoneLimit);
        builder.Property(customer => customer.PhoneDigits).HasColumnName("phone_digits").HasMaxLength(CustomerProfileRules.PhoneLimit);
        builder.Property(customer => customer.AvatarColor).HasColumnName("avatar_color").HasMaxLength(7).IsRequired();
        builder.Property(customer => customer.Tag).HasColumnName("tag").HasMaxLength(7).IsRequired();
        builder.Property(customer => customer.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(customer => customer.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(customer => customer.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(customer => customer.ArchivedAtUtc).HasColumnName("archived_at_utc");
    }
}
