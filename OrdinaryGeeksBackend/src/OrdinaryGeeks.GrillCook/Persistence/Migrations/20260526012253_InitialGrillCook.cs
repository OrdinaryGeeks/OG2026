using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.GrillCook.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialGrillCook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "grillcook");

            migrationBuilder.CreateTable(
                name: "CookSessions",
                schema: "grillcook",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    KnowledgeEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Food = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Cut = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Method = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TargetTimeMinutes = table.Column<int>(type: "int", nullable: true),
                    TargetTempF = table.Column<int>(type: "int", nullable: true),
                    TargetInternalF = table.Column<int>(type: "int", nullable: true),
                    ActualTimeMinutes = table.Column<int>(type: "int", nullable: true),
                    ActualTempF = table.Column<int>(type: "int", nullable: true),
                    ActualInternalF = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CookSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeEntries",
                schema: "grillcook",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Food = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Cut = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Method = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TempF = table.Column<int>(type: "int", nullable: true),
                    TimeMinutes = table.Column<int>(type: "int", nullable: true),
                    TimeUnit = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    InternalTargetF = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CookSessions_UserId_KnowledgeEntryId",
                schema: "grillcook",
                table: "CookSessions",
                columns: new[] { "UserId", "KnowledgeEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_CookSessions_UserId_StartedAt",
                schema: "grillcook",
                table: "CookSessions",
                columns: new[] { "UserId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeEntries_Food_Method",
                schema: "grillcook",
                table: "KnowledgeEntries",
                columns: new[] { "Food", "Method" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeEntries_UserId_Source",
                schema: "grillcook",
                table: "KnowledgeEntries",
                columns: new[] { "UserId", "Source" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CookSessions",
                schema: "grillcook");

            migrationBuilder.DropTable(
                name: "KnowledgeEntries",
                schema: "grillcook");
        }
    }
}
