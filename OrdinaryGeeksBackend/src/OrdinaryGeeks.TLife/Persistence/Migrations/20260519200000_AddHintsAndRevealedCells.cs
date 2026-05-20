using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHintsAndRevealedCells : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HintsUsed",
                schema: "tlife",
                table: "CrosswordDrafts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RevealedCellsJson",
                schema: "tlife",
                table: "CrosswordDrafts",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HintsUsed",
                schema: "tlife",
                table: "CrosswordDrafts");

            migrationBuilder.DropColumn(
                name: "RevealedCellsJson",
                schema: "tlife",
                table: "CrosswordDrafts");
        }
    }
}
