using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DB.Infra.Migrations
{
    /// <inheritdoc />
    public partial class ProductCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "commission_type",
                table: "monexup_orders",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "commission_value",
                table: "monexup_orders",
                type: "numeric(12,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "delivery_amount",
                table: "monexup_orders",
                type: "numeric(12,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "is_donation",
                table: "monexup_orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "product_code",
                table: "monexup_orders",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "product_id",
                table: "monexup_orders",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "product_name",
                table: "monexup_orders",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "monexup_product_categories",
                columns: table => new
                {
                    category_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_product_categories_pkey", x => x.category_id);
                    table.ForeignKey(
                        name: "monexup_fk_product_category_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "monexup_products",
                columns: table => new
                {
                    product_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: true),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    price_type = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    price = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    delivery_price = table.Column<decimal>(type: "numeric(12,2)", nullable: false, defaultValue: 0m),
                    commission_type = table.Column<int>(type: "integer", nullable: true),
                    commission_value = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    product_type = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    frequency = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_donation = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_products_pkey", x => x.product_id);
                    table.ForeignKey(
                        name: "monexup_fk_product_category",
                        column: x => x.category_id,
                        principalTable: "monexup_product_categories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "monexup_fk_product_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id");
                });

            migrationBuilder.CreateTable(
                name: "monexup_product_images",
                columns: table => new
                {
                    image_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    image_key = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_main = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_product_images_pkey", x => x.image_id);
                    table.ForeignKey(
                        name: "monexup_fk_product_image_product",
                        column: x => x.product_id,
                        principalTable: "monexup_products",
                        principalColumn: "product_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_monexup_orders_product",
                table: "monexup_orders",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_monexup_product_categories_network_id",
                table: "monexup_product_categories",
                column: "network_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_product_images_product",
                table: "monexup_product_images",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_monexup_products_category_id",
                table: "monexup_products",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_products_network",
                table: "monexup_products",
                column: "network_id");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_monexup_product_categories_network_name ON monexup_product_categories (network_id, lower(name));");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_monexup_products_network_code ON monexup_products (network_id, lower(code));");

            migrationBuilder.AddForeignKey(
                name: "monexup_fk_order_product",
                table: "monexup_orders",
                column: "product_id",
                principalTable: "monexup_products",
                principalColumn: "product_id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "monexup_fk_order_product",
                table: "monexup_orders");

            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_monexup_products_network_code;");

            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_monexup_product_categories_network_name;");

            migrationBuilder.DropTable(
                name: "monexup_product_images");

            migrationBuilder.DropTable(
                name: "monexup_products");

            migrationBuilder.DropTable(
                name: "monexup_product_categories");

            migrationBuilder.DropIndex(
                name: "ix_monexup_orders_product",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "commission_type",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "commission_value",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "delivery_amount",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "is_donation",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "product_code",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "product_id",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "product_name",
                table: "monexup_orders");
        }
    }
}
