using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMindChallenges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MindBrainTeasers",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Question = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Hint = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MindBrainTeasers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MindCompletions",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    GameType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DurationMs = table.Column<int>(type: "int", nullable: true),
                    RevealedAnswer = table.Column<bool>(type: "bit", nullable: false),
                    GotIt = table.Column<bool>(type: "bit", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MindCompletions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MindWordLists",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Words = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MindWordLists", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MindBrainTeasers_Category",
                schema: "tlife",
                table: "MindBrainTeasers",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_MindBrainTeasers_IsPublished",
                schema: "tlife",
                table: "MindBrainTeasers",
                column: "IsPublished");

            migrationBuilder.CreateIndex(
                name: "IX_MindCompletions_UserId",
                schema: "tlife",
                table: "MindCompletions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_MindCompletions_UserId_CompletedAt",
                schema: "tlife",
                table: "MindCompletions",
                columns: new[] { "UserId", "CompletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MindCompletions_UserId_GameType",
                schema: "tlife",
                table: "MindCompletions",
                columns: new[] { "UserId", "GameType" });

            migrationBuilder.CreateIndex(
                name: "IX_MindWordLists_Category",
                schema: "tlife",
                table: "MindWordLists",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_MindWordLists_IsPublished",
                schema: "tlife",
                table: "MindWordLists",
                column: "IsPublished");

            migrationBuilder.CreateIndex(
                name: "IX_MindWordLists_Slug",
                schema: "tlife",
                table: "MindWordLists",
                column: "Slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MindBrainTeasers",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "MindCompletions",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "MindWordLists",
                schema: "tlife");
        }
    }
}
