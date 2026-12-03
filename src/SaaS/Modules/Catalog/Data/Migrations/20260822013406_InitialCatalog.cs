using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Modules.Catalog.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // pg_trgm is shared infrastructure: create it when missing, but never drop it from this module's Down path.
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");
            migrationBuilder.CreateTable(
                name: "catalog_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    display_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    image_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    metadata = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    is_available = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    search_text = table.Column<string>(type: "character varying(1800)", maxLength: 1800, nullable: false),
                    search_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_items", x => x.id);
                    table.CheckConstraint("CK_catalog_items_display_amount", "display_amount IS NULL OR (display_amount >= 0 AND display_amount <= 1000000)");
                    table.CheckConstraint("CK_catalog_items_type", "type IN ('Product', 'Service', 'Contract', 'GiftCard')");
                    table.CheckConstraint("CK_catalog_items_name", "char_length(name) BETWEEN 1 AND 160 AND name !~ '(^[[:space:]]|[[:space:]]$)'");
                    table.CheckConstraint("CK_catalog_items_currency", "currency ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("CK_catalog_items_description", "description IS NULL OR (char_length(description) BETWEEN 1 AND 1000 AND description !~ '(^[[:space:]]|[[:space:]]$)')");
                    table.CheckConstraint("CK_catalog_items_image_url", "image_url IS NULL OR (char_length(image_url) BETWEEN 1 AND 2048 AND image_url !~ '(^[[:space:]]|[[:space:]]$)')");
                    table.CheckConstraint("CK_catalog_items_metadata", "metadata IS NULL OR (char_length(metadata) BETWEEN 1 AND 500 AND metadata !~ '(^[[:space:]]|[[:space:]]$)')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_items_tenant_id_is_active_type_id",
                table: "catalog_items",
                columns: new[] { "tenant_id", "is_active", "type", "id" });

            migrationBuilder.Sql("""
                ALTER TABLE catalog_items
                ADD COLUMN search_document tsvector
                GENERATED ALWAYS AS (to_tsvector('simple', search_text)) STORED;

                CREATE INDEX IX_catalog_items_search_document_gin
                ON catalog_items USING GIN (search_document);

                CREATE INDEX IX_catalog_items_search_text_trgm
                ON catalog_items USING GIN (search_text gin_trgm_ops);

                CREATE INDEX IX_catalog_items_search_name_trgm
                ON catalog_items USING GIN (search_name gin_trgm_ops);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "catalog_items");
        }
    }
}
