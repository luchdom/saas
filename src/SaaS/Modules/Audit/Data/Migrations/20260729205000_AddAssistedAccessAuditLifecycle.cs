using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Audit.Data.Migrations;

[DbContext(typeof(AuditDbContext))]
[Migration("20260729205000_AddAssistedAccessAuditLifecycle")]
public partial class AddAssistedAccessAuditLifecycle : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "AssistedAccessSessionId",
            table: "audit_events",
            type: "uuid",
            nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ExpiresAtUtc",
            table: "audit_events",
            type: "timestamp with time zone",
            nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "Reason",
            table: "audit_events",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "UX_audit_events_assisted_action",
            table: "audit_events",
            columns: new[] { "AssistedAccessSessionId", "Action" },
            unique: true,
            filter: "\"AssistedAccessSessionId\" IS NOT NULL");
        migrationBuilder.CreateIndex(
            name: "UX_audit_events_assisted_terminal",
            table: "audit_events",
            column: "AssistedAccessSessionId",
            unique: true,
            filter: "\"Action\" IN ('auth.assisted_access.denied', 'auth.assisted_access.expired', 'auth.assisted_access.ended')");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("UX_audit_events_assisted_action", "audit_events");
        migrationBuilder.DropIndex("UX_audit_events_assisted_terminal", "audit_events");
        migrationBuilder.DropColumn("AssistedAccessSessionId", "audit_events");
        migrationBuilder.DropColumn("ExpiresAtUtc", "audit_events");
        migrationBuilder.DropColumn("Reason", "audit_events");
    }
}
