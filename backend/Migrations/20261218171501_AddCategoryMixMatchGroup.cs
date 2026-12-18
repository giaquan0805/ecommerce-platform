using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ecommerce_platform.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryMixMatchGroup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MixMatchGroup",
                table: "Categories",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Unspecified");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MixMatchGroup",
                table: "Categories");
        }
    }
}
