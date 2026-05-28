using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.ShuffleUp.Migrations
{
    /// <inheritdoc />
    public partial class AddPoker : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PokerGameResults",
                schema: "shuffleup",
                columns: table => new
                {
                    PokerGameResultId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TableId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Variant = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Won = table.Column<bool>(type: "bit", nullable: false),
                    NetChips = table.Column<int>(type: "int", nullable: false),
                    BuyIn = table.Column<int>(type: "int", nullable: false),
                    PlayedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PokerGameResults", x => x.PokerGameResultId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PokerGameResults_UserId_PlayedAt",
                schema: "shuffleup",
                table: "PokerGameResults",
                columns: new[] { "UserId", "PlayedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PokerGameResults",
                schema: "shuffleup");
        }
    }
}
