using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.Arcade.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomMembers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RoomMembers",
                schema: "arcade",
                columns: table => new
                {
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LeftAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomMembers", x => new { x.RoomId, x.PlayerId });
                    table.ForeignKey(
                        name: "FK_RoomMembers_PlayerProfiles_PlayerId",
                        column: x => x.PlayerId,
                        principalSchema: "arcade",
                        principalTable: "PlayerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RoomMembers_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalSchema: "arcade",
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RoomMembers_PlayerId",
                schema: "arcade",
                table: "RoomMembers",
                column: "PlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_RoomMembers_RoomId_LeftAt",
                schema: "arcade",
                table: "RoomMembers",
                columns: new[] { "RoomId", "LeftAt" },
                filter: "[LeftAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoomMembers",
                schema: "arcade");
        }
    }
}
