using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Customers.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCustomers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    phone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    phone_digits = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    avatar_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    tag = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    archived_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customers", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("CK_customers_avatar_color", "avatar_color IN ('#db2777', '#2563eb', '#7c3aed', '#16a34a', '#d97706', '#0891b2', '#e11d48', '#4f46e5')");
                    table.CheckConstraint("CK_customers_full_name", "length(trim(full_name)) > 0");
                    table.CheckConstraint("CK_customers_tag", "tag IN ('New', 'Regular', 'Member', 'VIP')");
                    table.CheckConstraint("CK_customers_version", "version >= 1");
                });

            migrationBuilder.CreateIndex(
                name: "IX_customers_tenant_id_archived_at_utc_full_name_id",
                table: "customers",
                columns: new[] { "tenant_id", "archived_at_utc", "full_name", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customers");
        }
    }
}
