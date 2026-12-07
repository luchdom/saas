using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Catalog.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "brand",
                table: "catalog_items",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "duration_minutes",
                table: "catalog_items",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "icon",
                table: "catalog_items",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "stock_quantity",
                table: "catalog_items",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "tax_rate_id",
                table: "catalog_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tile_color",
                table: "catalog_items",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "version",
                table: "catalog_items",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.CreateTable(
                name: "catalog_tax_rates",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    normalized_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    rate = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_tax_rates", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("CK_catalog_tax_rates_rate", "rate BETWEEN 0 AND 100");
                });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_items_tenant_id_tax_rate_id",
                table: "catalog_items",
                columns: new[] { "tenant_id", "tax_rate_id" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_catalog_items_duration_minutes",
                table: "catalog_items",
                sql: "duration_minutes IS NULL OR duration_minutes > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_catalog_items_managed_tax_price",
                table: "catalog_items",
                sql: "tax_rate_id IS NULL OR (currency = 'BRL' AND type IN ('Product', 'Service') AND display_amount IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_catalog_items_stock_quantity",
                table: "catalog_items",
                sql: "stock_quantity IS NULL OR stock_quantity >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_tax_rates_tenant_id_normalized_name",
                table: "catalog_tax_rates",
                columns: new[] { "tenant_id", "normalized_name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_catalog_items_catalog_tax_rates_tenant_id_tax_rate_id",
                table: "catalog_items",
                columns: new[] { "tenant_id", "tax_rate_id" },
                principalTable: "catalog_tax_rates",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_catalog_items_catalog_tax_rates_tenant_id_tax_rate_id",
                table: "catalog_items");

            migrationBuilder.DropTable(
                name: "catalog_tax_rates");

            migrationBuilder.DropIndex(
                name: "IX_catalog_items_tenant_id_tax_rate_id",
                table: "catalog_items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_catalog_items_duration_minutes",
                table: "catalog_items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_catalog_items_managed_tax_price",
                table: "catalog_items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_catalog_items_stock_quantity",
                table: "catalog_items");

            migrationBuilder.DropColumn(
                name: "brand",
                table: "catalog_items");

            migrationBuilder.DropColumn(
                name: "duration_minutes",
                table: "catalog_items");

            migrationBuilder.DropColumn(
                name: "icon",
                table: "catalog_items");

            migrationBuilder.DropColumn(
                name: "stock_quantity",
                table: "catalog_items");

            migrationBuilder.DropColumn(
                name: "tax_rate_id",
                table: "catalog_items");

            migrationBuilder.DropColumn(
                name: "tile_color",
                table: "catalog_items");

            migrationBuilder.DropColumn(
                name: "version",
                table: "catalog_items");
        }
    }
}
