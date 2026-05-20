using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.Arcade.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchResultsAndEloProcessedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EloProcessedAt",
                schema: "arcade",
                table: "Rooms",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MatchResults",
                schema: "arcade",
                columns: table => new
                {
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<long>(type: "bigint", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchResults", x => new { x.RoomId, x.PlayerId });
                    table.ForeignKey(
                        name: "FK_MatchResults_PlayerProfiles_PlayerId",
                        column: x => x.PlayerId,
                        principalSchema: "arcade",
                        principalTable: "PlayerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchResults_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalSchema: "arcade",
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MatchResults_PlayerId",
                schema: "arcade",
                table: "MatchResults",
                column: "PlayerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MatchResults",
                schema: "arcade");

            migrationBuilder.DropColumn(
                name: "EloProcessedAt",
                schema: "arcade",
                table: "Rooms");
        }
    }
}
