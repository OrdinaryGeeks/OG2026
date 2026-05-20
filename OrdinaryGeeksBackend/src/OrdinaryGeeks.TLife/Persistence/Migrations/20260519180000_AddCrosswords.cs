using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCrosswords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrosswordCompletions",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PuzzleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BestDurationMs = table.Column<int>(type: "int", nullable: true),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    FirstCompletedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastCompletedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrosswordCompletions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CrosswordPuzzles",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    GridSize = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrosswordPuzzles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CrosswordEntries",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PuzzleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Clue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    StartRow = table.Column<int>(type: "int", nullable: false),
                    StartCol = table.Column<int>(type: "int", nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrosswordEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrosswordEntries_CrosswordPuzzles_PuzzleId",
                        column: x => x.PuzzleId,
                        principalSchema: "tlife",
                        principalTable: "CrosswordPuzzles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrosswordCompletions_UserId",
                schema: "tlife",
                table: "CrosswordCompletions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CrosswordCompletions_UserId_PuzzleId",
                schema: "tlife",
                table: "CrosswordCompletions",
                columns: new[] { "UserId", "PuzzleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrosswordEntries_PuzzleId",
                schema: "tlife",
                table: "CrosswordEntries",
                column: "PuzzleId");

            migrationBuilder.CreateIndex(
                name: "IX_CrosswordEntries_PuzzleId_Number_Direction",
                schema: "tlife",
                table: "CrosswordEntries",
                columns: new[] { "PuzzleId", "Number", "Direction" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrosswordPuzzles_Category",
                schema: "tlife",
                table: "CrosswordPuzzles",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_CrosswordPuzzles_CreatedByUserId",
                schema: "tlife",
                table: "CrosswordPuzzles",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CrosswordPuzzles_IsPublished",
                schema: "tlife",
                table: "CrosswordPuzzles",
                column: "IsPublished");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CrosswordCompletions",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "CrosswordEntries",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "CrosswordPuzzles",
                schema: "tlife");
        }
    }
}
