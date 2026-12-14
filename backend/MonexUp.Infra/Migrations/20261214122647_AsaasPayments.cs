using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DB.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AsaasPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Apaga o histórico ProxyPay (irreversível): comissões, itens e cobranças antigas.
            // Os ids de fatura do ProxyPay não têm correspondente no modelo novo.
            migrationBuilder.Sql("DELETE FROM monexup_invoice_fees;");
            migrationBuilder.Sql("DELETE FROM monexup_order_items;");
            migrationBuilder.Sql("DELETE FROM monexup_orders;");

            migrationBuilder.DropTable(
                name: "monexup_order_items");

            migrationBuilder.DropIndex(
                name: "IX_monexup_orders_network_id",
                table: "monexup_orders");

            migrationBuilder.DropIndex(
                name: "ix_monexup_orders_proxypay_invoice_id",
                table: "monexup_orders");

            migrationBuilder.DropIndex(
                name: "ix_monexup_networks_proxypay_store_id",
                table: "monexup_networks");

            migrationBuilder.DropIndex(
                name: "ix_monexup_invoice_fees_proxypay_invoice_user_role",
                table: "monexup_invoice_fees");

            migrationBuilder.DropColumn(
                name: "proxypay_invoice_id",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "proxypay_client_id",
                table: "monexup_networks");

            migrationBuilder.DropColumn(
                name: "proxypay_store_id",
                table: "monexup_networks");

            migrationBuilder.RenameColumn(
                name: "proxypay_invoice_id",
                table: "monexup_invoice_fees",
                newName: "payment_id");

            migrationBuilder.RenameIndex(
                name: "ix_monexup_invoice_fees_proxypay_invoice_id",
                table: "monexup_invoice_fees",
                newName: "ix_monexup_invoice_fees_payment_id");

            migrationBuilder.AlterColumn<long>(
                name: "user_id",
                table: "monexup_orders",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<decimal>(
                name: "amount",
                table: "monexup_orders",
                type: "numeric(12,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "canceled_at",
                table: "monexup_orders",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "card_brand",
                table: "monexup_orders",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "card_last4",
                table: "monexup_orders",
                type: "character(4)",
                fixedLength: true,
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "customer_document",
                table: "monexup_orders",
                type: "character varying(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "customer_email",
                table: "monexup_orders",
                type: "character varying(180)",
                maxLength: 180,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "customer_name",
                table: "monexup_orders",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "customer_phone",
                table: "monexup_orders",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "monexup_orders",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "frequency",
                table: "monexup_orders",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "gateway_customer_id",
                table: "monexup_orders",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gateway_subscription_id",
                table: "monexup_orders",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "payment_method",
                table: "monexup_orders",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "public_code",
                table: "monexup_orders",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "start_date",
                table: "monexup_orders",
                type: "date",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateTable(
                name: "monexup_order_payments",
                columns: table => new
                {
                    payment_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    gateway_payment_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    method = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    paid_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    due_date = table.Column<DateTime>(type: "date", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    pix_copy_paste = table.Column<string>(type: "text", nullable: true),
                    pix_expires_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    boleto_line = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    card_brand = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    card_last4 = table.Column<string>(type: "character(4)", fixedLength: true, maxLength: 4, nullable: true),
                    paid_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    applied_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    reversed_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_order_payments_pkey", x => x.payment_id);
                    table.ForeignKey(
                        name: "monexup_fk_order_payment_order",
                        column: x => x.order_id,
                        principalTable: "monexup_orders",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "monexup_payment_customers",
                columns: table => new
                {
                    customer_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    document = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    gateway_customer_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_payment_customers_pkey", x => x.customer_id);
                });

            migrationBuilder.CreateTable(
                name: "monexup_payment_events",
                columns: table => new
                {
                    event_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    gateway_event_id = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    event_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    gateway_payment_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    received_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    processed_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    error = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("monexup_payment_events_pkey", x => x.event_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_monexup_orders_network_status",
                table: "monexup_orders",
                columns: new[] { "network_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_monexup_orders_user",
                table: "monexup_orders",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_monexup_orders_gateway_subscription",
                table: "monexup_orders",
                column: "gateway_subscription_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_monexup_orders_public_code",
                table: "monexup_orders",
                column: "public_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_monexup_invoice_fees_payment_user_role",
                table: "monexup_invoice_fees",
                columns: new[] { "payment_id", "user_id", "role" },
                unique: true,
                filter: "payment_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_order_payments_gateway",
                table: "monexup_order_payments",
                column: "gateway_payment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_order_payments_open_single",
                table: "monexup_order_payments",
                column: "order_id",
                unique: true,
                filter: "status = 1 AND method <> 3");

            migrationBuilder.CreateIndex(
                name: "ux_payment_customers_document",
                table: "monexup_payment_customers",
                column: "document",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_payment_events_gateway_event",
                table: "monexup_payment_events",
                column: "gateway_event_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "monexup_fk_invoice_fee_payment",
                table: "monexup_invoice_fees",
                column: "payment_id",
                principalTable: "monexup_order_payments",
                principalColumn: "payment_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // O Down recria a estrutura anterior vazia: os dados do modelo novo não têm volta.
            migrationBuilder.Sql("DELETE FROM monexup_invoice_fees;");
            migrationBuilder.Sql("DELETE FROM monexup_orders;");

            migrationBuilder.DropForeignKey(
                name: "monexup_fk_invoice_fee_payment",
                table: "monexup_invoice_fees");

            migrationBuilder.DropTable(
                name: "monexup_order_payments");

            migrationBuilder.DropTable(
                name: "monexup_payment_customers");

            migrationBuilder.DropTable(
                name: "monexup_payment_events");

            migrationBuilder.DropIndex(
                name: "ix_monexup_orders_network_status",
                table: "monexup_orders");

            migrationBuilder.DropIndex(
                name: "ix_monexup_orders_user",
                table: "monexup_orders");

            migrationBuilder.DropIndex(
                name: "ux_monexup_orders_gateway_subscription",
                table: "monexup_orders");

            migrationBuilder.DropIndex(
                name: "ux_monexup_orders_public_code",
                table: "monexup_orders");

            migrationBuilder.DropIndex(
                name: "ix_monexup_invoice_fees_payment_user_role",
                table: "monexup_invoice_fees");

            migrationBuilder.DropColumn(
                name: "amount",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "canceled_at",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "card_brand",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "card_last4",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "customer_document",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "customer_email",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "customer_name",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "customer_phone",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "description",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "frequency",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "gateway_customer_id",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "gateway_subscription_id",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "payment_method",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "public_code",
                table: "monexup_orders");

            migrationBuilder.DropColumn(
                name: "start_date",
                table: "monexup_orders");

            migrationBuilder.RenameColumn(
                name: "payment_id",
                table: "monexup_invoice_fees",
                newName: "proxypay_invoice_id");

            migrationBuilder.RenameIndex(
                name: "ix_monexup_invoice_fees_payment_id",
                table: "monexup_invoice_fees",
                newName: "ix_monexup_invoice_fees_proxypay_invoice_id");

            migrationBuilder.AlterColumn<long>(
                name: "user_id",
                table: "monexup_orders",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddColumn<long>(
                name: "proxypay_invoice_id",
                table: "monexup_orders",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "proxypay_client_id",
                table: "monexup_networks",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "proxypay_store_id",
                table: "monexup_networks",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "monexup_order_items",
                columns: table => new
                {
                    item_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: true),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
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

            migrationBuilder.CreateIndex(
                name: "IX_monexup_orders_network_id",
                table: "monexup_orders",
                column: "network_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_orders_proxypay_invoice_id",
                table: "monexup_orders",
                column: "proxypay_invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_networks_proxypay_store_id",
                table: "monexup_networks",
                column: "proxypay_store_id");

            migrationBuilder.CreateIndex(
                name: "ix_monexup_invoice_fees_proxypay_invoice_user_role",
                table: "monexup_invoice_fees",
                columns: new[] { "proxypay_invoice_id", "user_id", "role" },
                unique: true,
                filter: "proxypay_invoice_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_monexup_order_items_order_id",
                table: "monexup_order_items",
                column: "order_id");
        }
    }
}
