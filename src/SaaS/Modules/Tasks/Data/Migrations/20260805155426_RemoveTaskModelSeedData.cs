using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Tasks.Data.Migrations
{
    /// <summary>
    /// Marks the transition away from model-managed seed metadata without modifying existing rows.
    /// </summary>
    public partial class RemoveTaskModelSeedData : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
