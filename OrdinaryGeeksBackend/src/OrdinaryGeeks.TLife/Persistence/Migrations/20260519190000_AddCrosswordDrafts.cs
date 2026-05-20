using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCrosswordDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrosswordDrafts",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PuzzleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CellsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrosswordDrafts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrosswordDrafts_UserId_PuzzleId",
                schema: "tlife",
                table: "CrosswordDrafts",
                columns: new[] { "UserId", "PuzzleId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CrosswordDrafts",
                schema: "tlife");
        }
    }
}
