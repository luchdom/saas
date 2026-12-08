using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Orders.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSaleDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "order_sale_registers",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Snapshot = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_sale_registers", x => new { x.TenantId, x.RegisterId });
                    table.CheckConstraint("CK_order_sale_registers_version", "\"Version\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "order_sale_draft_commands",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisterId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommandId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Fingerprint = table.Column<byte[]>(type: "bytea", nullable: false),
                    AppliedVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_sale_draft_commands", x => new { x.TenantId, x.RegisterId, x.CommandId });
                    table.CheckConstraint("CK_order_sale_draft_commands_fingerprint", "octet_length(\"Fingerprint\") = 32");
                    table.CheckConstraint("CK_order_sale_draft_commands_version", "\"AppliedVersion\" > 0");
                    table.ForeignKey(
                        name: "FK_order_sale_draft_commands_order_sale_registers_TenantId_Reg~",
                        columns: x => new { x.TenantId, x.RegisterId },
                        principalTable: "order_sale_registers",
                        principalColumns: new[] { "TenantId", "RegisterId" },
                        onDelete: ReferentialAction.Restrict);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_sale_draft_commands");

            migrationBuilder.DropTable(
                name: "order_sale_registers");
        }
    }
}
