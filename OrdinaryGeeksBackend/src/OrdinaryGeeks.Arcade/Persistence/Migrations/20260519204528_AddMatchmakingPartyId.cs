using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.Arcade.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchmakingPartyId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PartyId",
                schema: "arcade",
                table: "MatchmakingQueue",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchmakingQueue_PartyId",
                schema: "arcade",
                table: "MatchmakingQueue",
                column: "PartyId",
                filter: "[RoomId] IS NULL AND [PartyId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_MatchmakingQueue_Groups_PartyId",
                schema: "arcade",
                table: "MatchmakingQueue",
                column: "PartyId",
                principalSchema: "arcade",
                principalTable: "Groups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MatchmakingQueue_Groups_PartyId",
                schema: "arcade",
                table: "MatchmakingQueue");

            migrationBuilder.DropIndex(
                name: "IX_MatchmakingQueue_PartyId",
                schema: "arcade",
                table: "MatchmakingQueue");

            migrationBuilder.DropColumn(
                name: "PartyId",
                schema: "arcade",
                table: "MatchmakingQueue");
        }
    }
}
