using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Staff.Data.Migrations
{
    public partial class InitialStaffDirectory : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "staff_profiles",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    avatar_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    full_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    phone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_staff_profiles", row => new { row.tenant_id, row.id });
                    table.CheckConstraint("CK_staff_profiles_avatar_color", "avatar_color IN ('#db2777', '#2563eb', '#7c3aed', '#16a34a', '#d97706', '#0891b2', '#e11d48', '#4f46e5')");
                    table.CheckConstraint("CK_staff_profiles_full_name", "char_length(full_name) > 0 AND full_name !~ '(^[[:space:]]|[[:space:]]$)'");
                    table.CheckConstraint("CK_staff_profiles_version", "version > 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_staff_profiles_tenant_id_is_active_full_name_id",
                table: "staff_profiles",
                columns: new[] { "tenant_id", "is_active", "full_name", "id" });
        }

        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropTable(name: "staff_profiles");
    }
}
