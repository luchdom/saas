using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Tasks.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlignTaskSeedTenantIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "tasks",
                keyColumn: "Id",
                keyValue: new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f001"),
                column: "TenantId",
                value: new Guid("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"));

            migrationBuilder.UpdateData(
                table: "tasks",
                keyColumn: "Id",
                keyValue: new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f002"),
                column: "TenantId",
                value: new Guid("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"));

            migrationBuilder.UpdateData(
                table: "tasks",
                keyColumn: "Id",
                keyValue: new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f003"),
                column: "TenantId",
                value: new Guid("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202"));

            migrationBuilder.UpdateData(
                table: "tasks",
                keyColumn: "Id",
                keyValue: new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f004"),
                column: "TenantId",
                value: new Guid("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03202"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "tasks",
                keyColumn: "Id",
                keyValue: new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f001"),
                column: "TenantId",
                value: new Guid("12bc6e80-5943-4dab-aec0-a8c58b330001"));

            migrationBuilder.UpdateData(
                table: "tasks",
                keyColumn: "Id",
                keyValue: new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f002"),
                column: "TenantId",
                value: new Guid("12bc6e80-5943-4dab-aec0-a8c58b330001"));

            migrationBuilder.UpdateData(
                table: "tasks",
                keyColumn: "Id",
                keyValue: new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f003"),
                column: "TenantId",
                value: new Guid("12bc6e80-5943-4dab-aec0-a8c58b330002"));

            migrationBuilder.UpdateData(
                table: "tasks",
                keyColumn: "Id",
                keyValue: new Guid("8b6f0f03-c2c3-48be-a279-6a9ad6e5f004"),
                column: "TenantId",
                value: new Guid("12bc6e80-5943-4dab-aec0-a8c58b330002"));
        }
    }
}
