using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ecommerce_platform.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceDatabaseSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShopAISubscriptions_ShopId",
                table: "ShopAISubscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_StatusPaidAt",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_AIPackagePayments_TransactionReference",
                table: "AIPackagePayments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AIPackagePayments_StatusPaidAt",
                table: "AIPackagePayments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AIPackagePayments_TransactionReference",
                table: "AIPackagePayments");

            migrationBuilder.AddColumn<string>(
                name: "BannerPublicId",
                table: "Shops",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoPublicId",
                table: "Shops",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublicId",
                table: "ProductImages",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ChangedByUserId",
                table: "OrderStatusHistory",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "ProductImageUrl",
                table: "OrderItems",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PaymentTransactions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CheckoutId = table.Column<long>(type: "bigint", nullable: true),
                    AIPackagePaymentId = table.Column<long>(type: "bigint", nullable: true),
                    Provider = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OrderCode = table.Column<long>(type: "bigint", nullable: false),
                    PaymentLinkId = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    TransactionReference = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CheckoutUrl = table.Column<string>(type: "text", nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PaidAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTransactions", x => x.Id);
                    table.CheckConstraint("CK_PaymentTransactions_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_PaymentTransactions_OrderCode", "\"OrderCode\" > 0");
                    table.CheckConstraint("CK_PaymentTransactions_PaymentTarget", "(\r\n    \"CheckoutId\" IS NOT NULL\r\n    AND \"AIPackagePaymentId\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"CheckoutId\" IS NULL\r\n    AND \"AIPackagePaymentId\" IS NOT NULL\r\n)");
                    table.CheckConstraint("CK_PaymentTransactions_StatusPaidAt", "(\r\n    \"Status\" = 'Paid'\r\n    AND \"PaidAt\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" IN ('Pending', 'Failed', 'Cancelled', 'Expired')\r\n    AND \"PaidAt\" IS NULL\r\n)");
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_AIPackagePayments_AIPackagePaymentId",
                        column: x => x.AIPackagePaymentId,
                        principalTable: "AIPackagePayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Checkouts_CheckoutId",
                        column: x => x.CheckoutId,
                        principalTable: "Checkouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductReviews",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    ProductId = table.Column<long>(type: "bigint", nullable: false),
                    OrderItemId = table.Column<long>(type: "bigint", nullable: false),
                    Rating = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsHidden = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductReviews", x => x.Id);
                    table.CheckConstraint("CK_ProductReviews_Rating", "\"Rating\" BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_ProductReviews_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductReviews_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductReviews_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShopAISubscriptions_ShopId",
                table: "ShopAISubscriptions",
                column: "ShopId",
                unique: true,
                filter: "\"Status\" IN ('Active', 'PendingPayment')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_StatusPaidAt",
                table: "Payments",
                sql: "(\r\n    \"Status\" IN ('Paid', 'PendingRefund', 'Refunded')\r\n    AND \"PaidAt\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" IN ('Pending', 'Failed', 'Cancelled')\r\n    AND \"PaidAt\" IS NULL\r\n)");

            migrationBuilder.CreateIndex(
                name: "IX_AIPackagePayments_TransactionReference",
                table: "AIPackagePayments",
                column: "TransactionReference",
                unique: true,
                filter: "\"TransactionReference\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AIPackagePayments_StatusPaidAt",
                table: "AIPackagePayments",
                sql: "(\r\n    \"Status\" IN ('Paid', 'PendingRefund', 'Refunded')\r\n    AND \"PaidAt\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" IN ('Pending', 'Rejected', 'Cancelled', 'Failed')\r\n    AND \"PaidAt\" IS NULL\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AIPackagePayments_TransactionReference",
                table: "AIPackagePayments",
                sql: "\"Status\" NOT IN ('Paid', 'PendingRefund', 'Refunded')\r\nOR \"Amount\" = 0\r\nOR\r\n(\r\n    \"TransactionReference\" IS NOT NULL\r\n    AND LENGTH(TRIM(\"TransactionReference\")) > 0\r\n)");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_AIPackagePaymentId",
                table: "PaymentTransactions",
                column: "AIPackagePaymentId",
                unique: true,
                filter: "\"AIPackagePaymentId\" IS NOT NULL AND \"Status\" = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_CheckoutId",
                table: "PaymentTransactions",
                column: "CheckoutId",
                unique: true,
                filter: "\"CheckoutId\" IS NOT NULL AND \"Status\" = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_OrderCode",
                table: "PaymentTransactions",
                column: "OrderCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PaymentLinkId",
                table: "PaymentTransactions",
                column: "PaymentLinkId",
                unique: true,
                filter: "\"PaymentLinkId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_TransactionReference",
                table: "PaymentTransactions",
                column: "TransactionReference",
                unique: true,
                filter: "\"TransactionReference\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProductReviews_OrderItemId",
                table: "ProductReviews",
                column: "OrderItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductReviews_ProductId_CreatedAt",
                table: "ProductReviews",
                columns: new[] { "ProductId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductReviews_UserId",
                table: "ProductReviews",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentTransactions");

            migrationBuilder.DropTable(
                name: "ProductReviews");

            migrationBuilder.DropIndex(
                name: "IX_ShopAISubscriptions_ShopId",
                table: "ShopAISubscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_StatusPaidAt",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_AIPackagePayments_TransactionReference",
                table: "AIPackagePayments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AIPackagePayments_StatusPaidAt",
                table: "AIPackagePayments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AIPackagePayments_TransactionReference",
                table: "AIPackagePayments");

            migrationBuilder.DropColumn(
                name: "BannerPublicId",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "LogoPublicId",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "PublicId",
                table: "ProductImages");

            migrationBuilder.DropColumn(
                name: "ProductImageUrl",
                table: "OrderItems");

            migrationBuilder.AlterColumn<string>(
                name: "ChangedByUserId",
                table: "OrderStatusHistory",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShopAISubscriptions_ShopId",
                table: "ShopAISubscriptions",
                column: "ShopId",
                unique: true,
                filter: "\"Status\" = 'Active'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_StatusPaidAt",
                table: "Payments",
                sql: "(\r\n    \"Status\" = 'Paid'\r\n    AND \"PaidAt\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" IN ('Pending', 'Failed', 'Cancelled')\r\n    AND \"PaidAt\" IS NULL\r\n)");

            migrationBuilder.CreateIndex(
                name: "IX_AIPackagePayments_TransactionReference",
                table: "AIPackagePayments",
                column: "TransactionReference",
                unique: true,
                filter: "\"Status\" = 'Paid'\r\nAND \"TransactionReference\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AIPackagePayments_StatusPaidAt",
                table: "AIPackagePayments",
                sql: "(\r\n    \"Status\" = 'Paid'\r\n    AND \"PaidAt\" IS NOT NULL\r\n    AND \"ConfirmedByUserId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" IN ('Pending', 'Rejected', 'Cancelled')\r\n    AND \"PaidAt\" IS NULL\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AIPackagePayments_TransactionReference",
                table: "AIPackagePayments",
                sql: "\"Status\" <> 'Paid'\r\nOR \"Amount\" = 0\r\nOR\r\n(\r\n    \"TransactionReference\" IS NOT NULL\r\n    AND LENGTH(TRIM(\"TransactionReference\")) > 0\r\n)");
        }
    }
}
