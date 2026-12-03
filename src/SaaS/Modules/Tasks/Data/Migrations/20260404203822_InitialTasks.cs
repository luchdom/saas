using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SaaS.Modules.Tasks.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tasks", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "tasks",
                columns: new[] { "Id", "CreatedAtUtc", "Description", "Status", "TenantId", "Title", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f001"), new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Capture the reference architecture in repo docs and validation scripts.", "Todo", new Guid("12bc6e80-5943-4dab-aec0-a8c58b330001"), "Document the modular monolith baseline", new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f002"), new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Ensure local bootstrap and readiness diagnostics confirm database availability.", "InProgress", new Guid("12bc6e80-5943-4dab-aec0-a8c58b330001"), "Add PostgreSQL readiness checks", new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f003"), new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Use the Tasks module as the canonical example for future slices.", "Done", new Guid("12bc6e80-5943-4dab-aec0-a8c58b330002"), "Deliver a reference Tasks vertical slice", new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f004"), new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Use a second tenant to prove API scoping and seed determinism.", "Todo", new Guid("12bc6e80-5943-4dab-aec0-a8c58b330002"), "Verify tenant-scoped task access", new DateTime(2026, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_tasks_TenantId_CreatedAtUtc",
                table: "tasks",
                columns: new[] { "TenantId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tasks");
        }
    }
}
