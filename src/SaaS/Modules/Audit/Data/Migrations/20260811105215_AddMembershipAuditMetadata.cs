using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Audit.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipAuditMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NewRole",
                table: "audit_events",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OldRole",
                table: "audit_events",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TargetMembershipId",
                table: "audit_events",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NewRole",
                table: "audit_events");

            migrationBuilder.DropColumn(
                name: "OldRole",
                table: "audit_events");

            migrationBuilder.DropColumn(
                name: "TargetMembershipId",
                table: "audit_events");
        }
    }
}
