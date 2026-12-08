using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Audit;
using SaaS.Modules.Orders.Data.Entities;

namespace SaaS.Modules.Orders.Data;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    internal DbSet<SaleRegisterEntity> SaleRegisters => Set<SaleRegisterEntity>();
    internal DbSet<SaleDraftCommandEntity> SaleDraftCommands => Set<SaleDraftCommandEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SaleRegisterEntity>(entity =>
        {
            entity.ToTable("order_sale_registers", table =>
                table.HasCheckConstraint("CK_order_sale_registers_version", @"""Version"" > 0"));
            entity.HasKey(register => new { register.TenantId, register.RegisterId });
            entity.Property(register => register.Version).IsConcurrencyToken();
            entity.Property(register => register.Snapshot).IsRequired().HasColumnType("jsonb");
        });

        modelBuilder.Entity<SaleDraftCommandEntity>(entity =>
        {
            entity.ToTable("order_sale_draft_commands", table =>
            {
                table.HasCheckConstraint("CK_order_sale_draft_commands_version", @"""AppliedVersion"" > 0");
                table.HasCheckConstraint("CK_order_sale_draft_commands_fingerprint", @"octet_length(""Fingerprint"") = 32");
            });
            entity.HasKey(command => new { command.TenantId, command.RegisterId, command.CommandId });
            entity.HasOne<SaleRegisterEntity>().WithMany().HasForeignKey(command => new { command.TenantId, command.RegisterId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.Property(command => command.ActorUserId).IsRequired().HasMaxLength(AuditEvent.UserIdMaximumLength);
            entity.Property(command => command.Fingerprint).IsRequired();
        });
    }
}
