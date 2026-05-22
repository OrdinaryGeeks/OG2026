using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLiveWorkoutSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LiveWorkoutSessions",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ExerciseName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastCalories = table.Column<int>(type: "int", nullable: false),
                    LastSampleAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalizedExerciseEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LiveWorkoutSessions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LiveWorkoutSessions_UserId",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LiveWorkoutSessions_UserId_EndedAt",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                columns: new[] { "UserId", "EndedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LiveWorkoutSessions",
                schema: "tlife");
        }
    }
}
