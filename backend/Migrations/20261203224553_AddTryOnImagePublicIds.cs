using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ecommerce_platform.Migrations
{
    /// <inheritdoc />
    public partial class AddTryOnImagePublicIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InputImagePublicId",
                table: "TryOnRequests",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OutputImagePublicId",
                table: "TryOnRequests",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InputImagePublicId",
                table: "TryOnRequests");

            migrationBuilder.DropColumn(
                name: "OutputImagePublicId",
                table: "TryOnRequests");
        }
    }
}
