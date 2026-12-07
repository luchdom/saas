using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Modules.Staff.Data.Entities;

namespace SaaS.Modules.Staff.Data.Configurations;

public sealed class StaffEntityConfiguration : IEntityTypeConfiguration<StaffEntity>
{
    public void Configure(EntityTypeBuilder<StaffEntity> builder)
    {
        builder.ToTable("staff_profiles", table =>
        {
            table.HasCheckConstraint("CK_staff_profiles_full_name", "char_length(full_name) > 0 AND full_name !~ '(^[[:space:]]|[[:space:]]$)'");
            table.HasCheckConstraint("CK_staff_profiles_avatar_color", "avatar_color IN ('#db2777', '#2563eb', '#7c3aed', '#16a34a', '#d97706', '#0891b2', '#e11d48', '#4f46e5')");
            table.HasCheckConstraint("CK_staff_profiles_version", "version > 0");
        });
        builder.HasKey(staff => new { staff.TenantId, staff.Id });
        builder.HasIndex(staff => new { staff.TenantId, staff.IsActive, staff.FullName, staff.Id });
        builder.Property(staff => staff.TenantId).HasColumnName("tenant_id");
        builder.Property(staff => staff.Id).HasColumnName("id");
        builder.Property(staff => staff.FullName).HasColumnName("full_name").HasMaxLength(StaffRules.NameMaxLength).IsRequired();
        builder.Property(staff => staff.Email).HasColumnName("email").HasMaxLength(StaffRules.EmailMaxLength);
        builder.Property(staff => staff.Phone).HasColumnName("phone").HasMaxLength(StaffRules.PhoneMaxLength);
        builder.Property(staff => staff.AvatarColor).HasColumnName("avatar_color").HasMaxLength(7).IsRequired();
        builder.Property(staff => staff.Title).HasColumnName("title").HasMaxLength(StaffRules.TitleMaxLength);
        builder.Property(staff => staff.IsActive).HasColumnName("is_active");
        builder.Property(staff => staff.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(staff => staff.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(staff => staff.UpdatedAtUtc).HasColumnName("updated_at_utc");
    }
}
