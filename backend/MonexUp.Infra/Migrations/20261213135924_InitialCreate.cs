using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DB.Infra.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "monexup_invoice_commission_id_seq");

            migrationBuilder.CreateSequence(
                name: "monexup_network_id_seq");

            migrationBuilder.CreateSequence(
                name: "monexup_profile_id_seq");

            migrationBuilder.CreateTable(
                name: "monexup_networks",
                columns: table => new
                {
                    network_id = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('monexup_network_id_seq'::regclass)"),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: true),
                    commission = table.Column<double>(type: "double precision", nullable: false),
                    withdrawal_min = table.Column<double>(type: "double precision", nullable: false),
                    withdrawal_period = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    template = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    plan = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    image = table.Column<string>(type: "character varying(110)", maxLength: 110, nullable: true),
                    lofn_store_id = table.Column<long>(type: "bigint", nullable: true),
                    proxypay_store_id = table.Column<long>(type: "bigint", nullable: true),
                    proxypay_client_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_networks_pkey", x => x.network_id);
                });

            migrationBuilder.CreateTable(
                name: "monexup_users",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    slug = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    id_document = table.Column<string>(type: "character varying(18)", maxLength: 18, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    is_admin = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    failed_login_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    lockout_until = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(now() at time zone 'utc')"),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(now() at time zone 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_users_pkey", x => x.user_id);
                });

            migrationBuilder.CreateTable(
                name: "monexup_invoice_fees",
                columns: table => new
                {
                    fee_id = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('monexup_invoice_commission_id_seq'::regclass)"),
                    network_id = table.Column<long>(type: "bigint", nullable: true),
                    user_id = table.Column<long>(type: "bigint", nullable: true),
                    amount = table.Column<double>(type: "double precision", nullable: false),
                    paid_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    proxypay_invoice_id = table.Column<long>(type: "bigint", nullable: true),
                    reversed_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    paid_amount_cents_at_record = table.Column<long>(type: "bigint", nullable: true),
                    role = table.Column<int>(type: "integer", nullable: true),
                    withdrawal_due_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_pk_invoice_fee", x => x.fee_id);
                    table.ForeignKey(
                        name: "monexup_fk_fee_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id");
                });

            migrationBuilder.CreateTable(
                name: "monexup_network_invites",
                columns: table => new
                {
                    invite_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    inviter_user_id = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(now() at time zone 'utc')"),
                    consumed_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    consumed_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_network_invites_pkey", x => x.invite_id);
                    table.ForeignKey(
                        name: "monexup_fk_network_invite_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "monexup_orders",
                columns: table => new
                {
                    order_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    seller_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    proxypay_invoice_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_orders_pkey", x => x.order_id);
                    table.ForeignKey(
                        name: "monexup_fk_order_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id");
                });

            migrationBuilder.CreateTable(
                name: "monexup_product_links",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lofn_product_id = table.Column<long>(type: "bigint", nullable: false),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(now() at time zone 'utc')")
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

            migrationBuilder.CreateTable(
                name: "monexup_user_profiles",
                columns: table => new
                {
                    profile_id = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('monexup_profile_id_seq'::regclass)"),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    commission = table.Column<double>(type: "double precision", nullable: false),
                    level = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_user_profiles_pkey", x => x.profile_id);
                    table.ForeignKey(
                        name: "monexup_fk_user_profile_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id");
                });

            migrationBuilder.CreateTable(
                name: "monexup_withdrawals",
                columns: table => new
                {
                    withdrawal_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    duedate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_withdrawals_pkey", x => x.withdrawal_id);
                    table.ForeignKey(
                        name: "monexup_fk_withdrawal_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id");
                });

            migrationBuilder.CreateTable(
                name: "monexup_order_items",
                columns: table => new
                {
                    item_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    amount = table.Column<decimal>(type: "numeric", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_order_items_pkey", x => x.item_id);
                    table.ForeignKey(
                        name: "monexup_fk_order_item",
                        column: x => x.order_id,
                        principalTable: "monexup_orders",
                        principalColumn: "order_id");
                });

            migrationBuilder.CreateTable(
                name: "monexup_user_networks",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    network_id = table.Column<long>(type: "bigint", nullable: false),
                    profile_id = table.Column<long>(type: "bigint", nullable: true),
                    referrer_id = table.Column<long>(type: "bigint", nullable: true),
                    role = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    invited_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_pk_user_network", x => new { x.user_id, x.network_id });
                    table.ForeignKey(
                        name: "monexup_fk_user_network_network",
                        column: x => x.network_id,
                        principalTable: "monexup_networks",
                        principalColumn: "network_id");
                    table.ForeignKey(
                        name: "monexup_fk_user_network_profile",
                        column: x => x.profile_id,
                        principalTable: "monexup_user_profiles",
                        principalColumn: "profile_id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_monexup_invoice_fees_network_unreversed",
                table: "monexup_invoice_fees",
                column: "network_id",
                filter: "reversed_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_invoice_fees_proxypay_invoice_id",
                table: "monexup_invoice_fees",
                column: "proxypay_invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_invoice_fees_proxypay_invoice_user_role",
                table: "monexup_invoice_fees",
                columns: new[] { "proxypay_invoice_id", "user_id", "role" },
                unique: true,
                filter: "proxypay_invoice_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_network_invites_network_status",
                table: "monexup_network_invites",
                columns: new[] { "network_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_monexup_network_invites_pending",
                table: "monexup_network_invites",
                columns: new[] { "network_id", "email" },
                unique: true,
                filter: "status = 1");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_networks_lofn_store_id",
                table: "monexup_networks",
                column: "lofn_store_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_networks_proxypay_store_id",
                table: "monexup_networks",
                column: "proxypay_store_id");

            migrationBuilder.CreateIndex(
                name: "IX_monexup_order_items_order_id",
                table: "monexup_order_items",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_monexup_orders_network_id",
                table: "monexup_orders",
                column: "network_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_orders_proxypay_invoice_id",
                table: "monexup_orders",
                column: "proxypay_invoice_id");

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

            migrationBuilder.CreateIndex(
                name: "IX_monexup_user_networks_network_id",
                table: "monexup_user_networks",
                column: "network_id");

            migrationBuilder.CreateIndex(
                name: "IX_monexup_user_networks_profile_id",
                table: "monexup_user_networks",
                column: "profile_id");

            migrationBuilder.CreateIndex(
                name: "IX_monexup_user_profiles_network_id",
                table: "monexup_user_profiles",
                column: "network_id");

            migrationBuilder.CreateIndex(
                name: "ux_monexup_users_email",
                table: "monexup_users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_monexup_users_slug",
                table: "monexup_users",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_monexup_withdrawals_network_id",
                table: "monexup_withdrawals",
                column: "network_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "monexup_invoice_fees");

            migrationBuilder.DropTable(
                name: "monexup_network_invites");

            migrationBuilder.DropTable(
                name: "monexup_order_items");

            migrationBuilder.DropTable(
                name: "monexup_product_links");

            migrationBuilder.DropTable(
                name: "monexup_user_networks");

            migrationBuilder.DropTable(
                name: "monexup_users");

            migrationBuilder.DropTable(
                name: "monexup_withdrawals");

            migrationBuilder.DropTable(
                name: "monexup_orders");

            migrationBuilder.DropTable(
                name: "monexup_user_profiles");

            migrationBuilder.DropTable(
                name: "monexup_networks");

            migrationBuilder.DropSequence(
                name: "monexup_invoice_commission_id_seq");

            migrationBuilder.DropSequence(
                name: "monexup_network_id_seq");

            migrationBuilder.DropSequence(
                name: "monexup_profile_id_seq");
        }
    }
}
