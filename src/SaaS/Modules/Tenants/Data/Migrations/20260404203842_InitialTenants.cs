using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SaaS.Modules.Tenants.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialTenants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tenant_memberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_memberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tenant_memberships_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "tenants",
                columns: new[] { "Id", "CreatedAtUtc", "Name", "Slug", "Status", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"), new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Example Retail", "example-retail", "Active", new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202"), new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "SaaS Starter Demo", "starter-demo", "Active", new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "tenant_memberships",
                columns: new[] { "Id", "CreatedAtUtc", "Role", "TenantId", "UserId" },
                values: new object[,]
                {
                    { new Guid("7f6388f2-b1c5-46d3-9a49-06ac1cfa1201"), new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Owner", new Guid("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"), "dev-user-001" },
                    { new Guid("7f6388f2-b1c5-46d3-9a49-06ac1cfa1202"), new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Admin", new Guid("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202"), "dev-user-001" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_memberships_TenantId_UserId",
                table: "tenant_memberships",
                columns: new[] { "TenantId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenants_Slug",
                table: "tenants",
                column: "Slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tenant_memberships");

            migrationBuilder.DropTable(
                name: "tenants");
        }
    }
}
