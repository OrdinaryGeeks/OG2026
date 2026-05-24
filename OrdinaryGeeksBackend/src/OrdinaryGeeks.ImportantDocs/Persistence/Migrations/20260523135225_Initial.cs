using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.ImportantDocs.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "importantdocs");

            migrationBuilder.CreateTable(
                name: "Documents",
                schema: "importantdocs",
                columns: table => new
                {
                    ImportantDocumentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    HasPassword = table.Column<bool>(type: "bit", nullable: false),
                    KdfSalt = table.Column<byte[]>(type: "varbinary(64)", maxLength: 64, nullable: true),
                    KdfIterations = table.Column<int>(type: "int", nullable: false),
                    WrappedDek = table.Column<byte[]>(type: "varbinary(128)", maxLength: 128, nullable: false),
                    WrapNonce = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false),
                    ContentNonce = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false),
                    PasswordVerifier = table.Column<byte[]>(type: "varbinary(64)", maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documents", x => x.ImportantDocumentId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_ObjectKey",
                schema: "importantdocs",
                table: "Documents",
                column: "ObjectKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_UserId_CreatedAt",
                schema: "importantdocs",
                table: "Documents",
                columns: new[] { "UserId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Documents",
                schema: "importantdocs");
        }
    }
}
