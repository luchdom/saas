using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaaS.Modules.Billing.Data.Entities;

namespace SaaS.Modules.Billing.Data.Configurations;

public sealed class TenantSubscriptionEntityConfiguration : IEntityTypeConfiguration<TenantSubscriptionEntity>
{
    public const string CurrentFilter = "\"Status\" <> 'Canceled'";
    public const string ProviderReferenceFilter = "\"ExternalSubscriptionId\" IS NOT NULL";
    public const string PeriodConstraint = "(\"CurrentPeriodStartUtc\" IS NULL AND \"CurrentPeriodEndUtc\" IS NULL) OR (\"CurrentPeriodStartUtc\" IS NOT NULL AND \"CurrentPeriodEndUtc\" IS NOT NULL AND \"CurrentPeriodEndUtc\" > \"CurrentPeriodStartUtc\")";

    public void Configure(EntityTypeBuilder<TenantSubscriptionEntity> builder)
    {
        builder.ToTable("tenant_subscriptions", table => table.HasCheckConstraint("CK_tenant_subscriptions_period", PeriodConstraint));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.Provider).HasMaxLength(32).IsRequired();
        builder.Property(x => x.ExternalCustomerId).HasMaxLength(200);
        builder.Property(x => x.ExternalSubscriptionId).HasMaxLength(200);
        builder.Property(x => x.PlanCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(32).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        builder.HasIndex(x => x.TenantId).IsUnique().HasFilter(CurrentFilter);
        builder.HasIndex(x => new { x.Provider, x.ExternalSubscriptionId }).IsUnique().HasFilter(ProviderReferenceFilter);
    }
}
