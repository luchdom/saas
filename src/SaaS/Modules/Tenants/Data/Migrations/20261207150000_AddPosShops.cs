using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Tenants.Data.Migrations
{
    public partial class AddPosShops : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pos_shops",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocationName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RegisterId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisterName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PricesIncludeTax = table.Column<bool>(type: "boolean", nullable: false),
                    InitialOwnerUserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pos_shops", row => row.TenantId);
                    table.ForeignKey(
                        name: "FK_pos_shops_tenants_TenantId",
                        column: row => row.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pos_shops_LocationId",
                table: "pos_shops",
                column: "LocationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pos_shops_RegisterId",
                table: "pos_shops",
                column: "RegisterId",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropTable(name: "pos_shops");
    }
}
