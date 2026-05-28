using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.Wardrobe.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWardrobeBackup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WardrobeBackups",
                schema: "wardrobe",
                columns: table => new
                {
                    WardrobeBackupId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WardrobeBackups", x => x.WardrobeBackupId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WardrobeBackups_UserId",
                schema: "wardrobe",
                table: "WardrobeBackups",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WardrobeBackups",
                schema: "wardrobe");
        }
    }
}
