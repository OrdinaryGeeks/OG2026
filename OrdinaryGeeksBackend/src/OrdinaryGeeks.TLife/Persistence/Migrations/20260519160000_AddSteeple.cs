using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSteeple : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SteepleTraditions",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Color = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    TeacherNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SteepleTraditions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SteepleTracks",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DurationDays = table.Column<int>(type: "int", nullable: false),
                    SourceAttribution = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SteepleTracks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SteepleTracks_SteepleTraditions_TraditionId",
                        column: x => x.TraditionId,
                        principalSchema: "tlife",
                        principalTable: "SteepleTraditions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SteepleEnrollments",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TrackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SteepleEnrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SteepleEnrollments_SteepleTracks_TrackId",
                        column: x => x.TrackId,
                        principalSchema: "tlife",
                        principalTable: "SteepleTracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SteepleLessons",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayNumber = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceReference = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SourceText = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    Context = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ReflectionPrompt = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Practice = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SteepleLessons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SteepleLessons_SteepleTracks_TrackId",
                        column: x => x.TrackId,
                        principalSchema: "tlife",
                        principalTable: "SteepleTracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SteepleLessonProgress",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reflection = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SteepleLessonProgress", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SteepleTraditions_Slug",
                schema: "tlife",
                table: "SteepleTraditions",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SteepleTracks_IsPublished",
                schema: "tlife",
                table: "SteepleTracks",
                column: "IsPublished");

            migrationBuilder.CreateIndex(
                name: "IX_SteepleTracks_TraditionId",
                schema: "tlife",
                table: "SteepleTracks",
                column: "TraditionId");

            migrationBuilder.CreateIndex(
                name: "IX_SteepleTracks_TraditionId_Slug",
                schema: "tlife",
                table: "SteepleTracks",
                columns: new[] { "TraditionId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SteepleEnrollments_TrackId",
                schema: "tlife",
                table: "SteepleEnrollments",
                column: "TrackId");

            migrationBuilder.CreateIndex(
                name: "IX_SteepleEnrollments_UserId",
                schema: "tlife",
                table: "SteepleEnrollments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SteepleEnrollments_UserId_IsActive",
                schema: "tlife",
                table: "SteepleEnrollments",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_SteepleEnrollments_UserId_TrackId",
                schema: "tlife",
                table: "SteepleEnrollments",
                columns: new[] { "UserId", "TrackId" });

            migrationBuilder.CreateIndex(
                name: "IX_SteepleLessons_TrackId",
                schema: "tlife",
                table: "SteepleLessons",
                column: "TrackId");

            migrationBuilder.CreateIndex(
                name: "IX_SteepleLessons_TrackId_DayNumber",
                schema: "tlife",
                table: "SteepleLessons",
                columns: new[] { "TrackId", "DayNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SteepleLessonProgress_UserId_LessonId",
                schema: "tlife",
                table: "SteepleLessonProgress",
                columns: new[] { "UserId", "LessonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SteepleLessonProgress_UserId_TrackId",
                schema: "tlife",
                table: "SteepleLessonProgress",
                columns: new[] { "UserId", "TrackId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SteepleEnrollments",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "SteepleLessons",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "SteepleLessonProgress",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "SteepleTracks",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "SteepleTraditions",
                schema: "tlife");
        }
    }
}
