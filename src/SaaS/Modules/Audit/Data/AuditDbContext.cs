using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Audit.Data.Entities;

namespace SaaS.Modules.Audit.Data;

public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public DbSet<AuditEventEntity> AuditEvents => Set<AuditEventEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<AuditEventEntity>(entity =>
        {
            entity.ToTable("audit_events");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ActorUserId).HasMaxLength(AuditEvent.UserIdMaximumLength);
            entity.Property(item => item.TargetUserId).HasMaxLength(AuditEvent.UserIdMaximumLength);
            entity.Property(item => item.Action).HasMaxLength(AuditEvent.ActionMaximumLength).IsRequired();
            entity.Property(item => item.Outcome).HasMaxLength(AuditEvent.OutcomeMaximumLength).IsRequired();
            entity.Property(item => item.CorrelationId).HasMaxLength(AuditEvent.CorrelationIdMaximumLength).IsRequired();
            entity.Property(item => item.OccurredAtUtc).IsRequired();
            entity.Property(item => item.Reason).HasMaxLength(AuditEvent.AssistedAccessReasonMaximumLength);
            entity.Property(item => item.OldRole).HasMaxLength(AuditEvent.MembershipRoleMaximumLength);
            entity.Property(item => item.NewRole).HasMaxLength(AuditEvent.MembershipRoleMaximumLength);
            entity.HasIndex(item => item.OccurredAtUtc);
            entity.HasIndex(item => new { item.TenantId, item.OccurredAtUtc });
            entity.HasIndex(item => new { item.AssistedAccessSessionId, item.Action })
                .HasDatabaseName("UX_audit_events_assisted_action")
                .IsUnique()
                .HasFilter("\"AssistedAccessSessionId\" IS NOT NULL");
            entity.HasIndex(item => item.AssistedAccessSessionId, "IX_AssistedAccessTerminal")
                .HasDatabaseName("UX_audit_events_assisted_terminal")
                .IsUnique()
                .HasFilter("\"Action\" IN ('auth.assisted_access.denied', 'auth.assisted_access.expired', 'auth.assisted_access.ended')");
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RejectMutations();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RejectMutations();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void RejectMutations()
    {
        if (ChangeTracker.Entries<AuditEventEntity>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Audit events are append-only.");
    }
}
