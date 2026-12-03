using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Tenants.Data.Migrations
{
    /// <inheritdoc />
    public partial class TransferMembershipOwnershipToMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The table is deliberately retained. The following Memberships migration adopts
            // the historical rows and becomes the sole owner of future schema changes.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Ownership-only handoff; there is no physical schema change to reverse here.
        }
    }
}
