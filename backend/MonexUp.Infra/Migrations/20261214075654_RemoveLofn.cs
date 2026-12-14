using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DB.Infra.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLofn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "monexup_product_links");

            migrationBuilder.DropIndex(
                name: "ix_monexup_networks_lofn_store_id",
                table: "monexup_networks");

            migrationBuilder.DropColumn(
                name: "lofn_store_id",
                table: "monexup_networks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "lofn_store_id",
                table: "monexup_networks",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "monexup_product_links",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(now() at time zone 'utc')"),
                    lofn_product_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_product_links_pkey", x => x.id);
                    table.ForeignKey(
                        name: "monexup_fk_product_link_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_monexup_networks_lofn_store_id",
                table: "monexup_networks",
                column: "lofn_store_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_product_links_lofn_product_id",
                table: "monexup_product_links",
                column: "lofn_product_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_monexup_product_links_network_user",
                table: "monexup_product_links",
                columns: new[] { "network_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_monexup_product_links_user",
                table: "monexup_product_links",
                column: "user_id");
        }
    }
}
