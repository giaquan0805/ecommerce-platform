using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ecommerce_platform.Migrations
{
    /// <inheritdoc />
    public partial class AddTryOnProcessingIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_TryOnRequests_UserId_Processing",
                table: "TryOnRequests",
                column: "UserId",
                unique: true,
                filter: "\"Status\" = 'Processing' AND \"QuotaStatus\" = 'Reserved'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_TryOnRequests_UserId_Processing",
                table: "TryOnRequests");
        }
    }
}
