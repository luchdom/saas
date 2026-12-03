using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Audit.Data.Migrations;

[DbContext(typeof(AuditDbContext))]
[Migration("20260729050000_InitialAudit")]
public partial class InitialAudit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "audit_events",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ActorUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                TargetUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                CorrelationId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_audit_events", x => x.Id));
        migrationBuilder.CreateIndex("IX_audit_events_OccurredAtUtc", "audit_events", "OccurredAtUtc");
        migrationBuilder.CreateIndex("IX_audit_events_TenantId_OccurredAtUtc", "audit_events", new[] { "TenantId", "OccurredAtUtc" });
        migrationBuilder.Sql("""
            CREATE FUNCTION reject_audit_event_mutation() RETURNS trigger
            LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'audit_events rows are append-only';
                RETURN OLD;
            END;
            $$;
            CREATE TRIGGER audit_events_append_only BEFORE UPDATE OR DELETE ON audit_events
            FOR EACH ROW EXECUTE FUNCTION reject_audit_event_mutation();
            CREATE TRIGGER audit_events_no_truncate BEFORE TRUNCATE ON audit_events
            FOR EACH STATEMENT EXECUTE FUNCTION reject_audit_event_mutation();
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS audit_events_no_truncate ON audit_events; DROP TRIGGER IF EXISTS audit_events_append_only ON audit_events; DROP FUNCTION IF EXISTS reject_audit_event_mutation();");
        migrationBuilder.DropTable("audit_events");
    }
}
