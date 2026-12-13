using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ecommerce_platform.Migrations
{
    /// <inheritdoc />
    public partial class AddProductModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BlockReason",
                table: "Products",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BlockedAt",
                table: "Products",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsBlockedByAdmin",
                table: "Products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_AdminBlock",
                table: "Products",
                sql: "(\r\n    \"IsBlockedByAdmin\" = TRUE\r\n    AND \"BlockReason\" IS NOT NULL\r\n    AND LENGTH(TRIM(\"BlockReason\")) > 0\r\n    AND \"BlockedAt\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"IsBlockedByAdmin\" = FALSE\r\n    AND \"BlockReason\" IS NULL\r\n    AND \"BlockedAt\" IS NULL\r\n)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_AdminBlock",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "BlockReason",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "BlockedAt",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsBlockedByAdmin",
                table: "Products");
        }
    }
}
