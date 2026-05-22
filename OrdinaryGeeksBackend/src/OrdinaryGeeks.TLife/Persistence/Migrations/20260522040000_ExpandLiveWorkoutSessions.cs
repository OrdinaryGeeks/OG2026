using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <summary>
    /// Expands a watch-streamed live session from "one exercise" into a full
    /// workout with multiple <c>LiveExerciseSegment</c> children, and adds
    /// HR/distance/type fields on the session itself.
    /// </summary>
    public partial class ExpandLiveWorkoutSessions : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // FinalizedExerciseEntryId is dropped — finalization no longer
            // mints an ExerciseEntry server-side (the phone owns that flow).
            migrationBuilder.DropColumn(
                name: "FinalizedExerciseEntryId",
                schema: "tlife",
                table: "LiveWorkoutSessions");

            migrationBuilder.AddColumn<string>(
                name: "WorkoutType",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "strength");

            migrationBuilder.AddColumn<int>(
                name: "LastHeartRate",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxHeartRate",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "HrSampleSum",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "HrSampleCount",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "DistanceMeters",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                type: "float",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LiveExerciseSegments",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LiveWorkoutSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CaloriesAtStart = table.Column<int>(type: "int", nullable: false),
                    CaloriesAtEnd = table.Column<int>(type: "int", nullable: true),
                    HrSumAtStart = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    HrCountAtStart = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    HrSumAtEnd = table.Column<long>(type: "bigint", nullable: true),
                    HrCountAtEnd = table.Column<int>(type: "int", nullable: true),
                    MaxHeartRate = table.Column<int>(type: "int", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LiveExerciseSegments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LiveExerciseSegments_LiveWorkoutSessions_LiveWorkoutSessionId",
                        column: x => x.LiveWorkoutSessionId,
                        principalSchema: "tlife",
                        principalTable: "LiveWorkoutSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LiveExerciseSegments_LiveWorkoutSessionId",
                schema: "tlife",
                table: "LiveExerciseSegments",
                column: "LiveWorkoutSessionId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LiveExerciseSegments",
                schema: "tlife");

            migrationBuilder.DropColumn(name: "WorkoutType", schema: "tlife", table: "LiveWorkoutSessions");
            migrationBuilder.DropColumn(name: "LastHeartRate", schema: "tlife", table: "LiveWorkoutSessions");
            migrationBuilder.DropColumn(name: "MaxHeartRate", schema: "tlife", table: "LiveWorkoutSessions");
            migrationBuilder.DropColumn(name: "HrSampleSum", schema: "tlife", table: "LiveWorkoutSessions");
            migrationBuilder.DropColumn(name: "HrSampleCount", schema: "tlife", table: "LiveWorkoutSessions");
            migrationBuilder.DropColumn(name: "DistanceMeters", schema: "tlife", table: "LiveWorkoutSessions");

            migrationBuilder.AddColumn<Guid>(
                name: "FinalizedExerciseEntryId",
                schema: "tlife",
                table: "LiveWorkoutSessions",
                type: "uniqueidentifier",
                nullable: true);
        }
    }
}
