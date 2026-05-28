using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.ShuffleUp.Migrations
{
    /// <inheritdoc />
    public partial class AddGinRummy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GinRummyGameResults",
                schema: "shuffleup",
                columns: table => new
                {
                    GinRummyGameResultId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TableId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Won = table.Column<bool>(type: "bit", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    PlayedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GinRummyGameResults", x => x.GinRummyGameResultId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GinRummyGameResults_UserId_PlayedAt",
                schema: "shuffleup",
                table: "GinRummyGameResults",
                columns: new[] { "UserId", "PlayedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GinRummyGameResults",
                schema: "shuffleup");
        }
    }
}
