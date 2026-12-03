using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Memberships.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdoptTenantMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "tenant_memberships",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "tenant_memberships",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "tenant_memberships",
                type: "bigint",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE tenant_memberships
                SET "Status" = 'Active', "UpdatedAtUtc" = "CreatedAtUtc", "Version" = 1
                WHERE "Status" IS NULL OR "UpdatedAtUtc" IS NULL OR "Version" IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "tenant_memberships",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "tenant_memberships",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "Version",
                table: "tenant_memberships",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_memberships_TenantId_Status_Role",
                table: "tenant_memberships",
                columns: new[] { "TenantId", "Status", "Role" });

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tenant_memberships_TenantId_Status_Role",
                table: "tenant_memberships");

            migrationBuilder.DropColumn(name: "Status", table: "tenant_memberships");
            migrationBuilder.DropColumn(name: "UpdatedAtUtc", table: "tenant_memberships");
            migrationBuilder.DropColumn(name: "Version", table: "tenant_memberships");
        }
    }
}
