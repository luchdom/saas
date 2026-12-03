using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Billing.Data.Migrations;

[DbContext(typeof(BillingDbContext))]
[Migration("20260729040000_InitialBilling")]
public partial class InitialBilling : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tenant_subscriptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                Provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ExternalCustomerId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ExternalSubscriptionId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                PlanCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                CurrentPeriodStartUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CurrentPeriodEndUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CancelAtPeriodEnd = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tenant_subscriptions", x => x.Id);
                table.CheckConstraint("CK_tenant_subscriptions_period", "(\"CurrentPeriodStartUtc\" IS NULL AND \"CurrentPeriodEndUtc\" IS NULL) OR (\"CurrentPeriodStartUtc\" IS NOT NULL AND \"CurrentPeriodEndUtc\" IS NOT NULL AND \"CurrentPeriodEndUtc\" > \"CurrentPeriodStartUtc\")");
            });

        migrationBuilder.CreateIndex(
            name: "IX_tenant_subscriptions_Provider_ExternalSubscriptionId",
            table: "tenant_subscriptions",
            columns: new[] { "Provider", "ExternalSubscriptionId" },
            unique: true,
            filter: "\"ExternalSubscriptionId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_tenant_subscriptions_TenantId",
            table: "tenant_subscriptions",
            column: "TenantId",
            unique: true,
            filter: "\"Status\" <> 'Canceled'");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "tenant_subscriptions");
}
