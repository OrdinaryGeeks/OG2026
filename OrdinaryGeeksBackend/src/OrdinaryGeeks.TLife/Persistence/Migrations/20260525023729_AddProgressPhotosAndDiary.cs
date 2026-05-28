using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProgressPhotosAndDiary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DiaryEntries",
                schema: "tlife",
                columns: table => new
                {
                    DiaryEntryId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    EntryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    BodyweightLbs = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    BodyFatPct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    CaloriesIn = table.Column<int>(type: "int", nullable: true),
                    CaloriesOut = table.Column<int>(type: "int", nullable: true),
                    WorkoutsCompleted = table.Column<int>(type: "int", nullable: true),
                    ProgressPhotoIdsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SharedToGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiaryEntries", x => x.DiaryEntryId);
                });

            migrationBuilder.CreateTable(
                name: "ProgressPhotos",
                schema: "tlife",
                columns: table => new
                {
                    ProgressPhotoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    Width = table.Column<int>(type: "int", nullable: true),
                    Height = table.Column<int>(type: "int", nullable: true),
                    Pose = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    BodyweightLbs = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CapturedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UploadConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgressPhotos", x => x.ProgressPhotoId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DiaryEntries_SharedToGroupId",
                schema: "tlife",
                table: "DiaryEntries",
                column: "SharedToGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_DiaryEntries_UserId_EntryDate",
                schema: "tlife",
                table: "DiaryEntries",
                columns: new[] { "UserId", "EntryDate" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_ProgressPhotos_ObjectKey",
                schema: "tlife",
                table: "ProgressPhotos",
                column: "ObjectKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgressPhotos_UserId_CapturedAt",
                schema: "tlife",
                table: "ProgressPhotos",
                columns: new[] { "UserId", "CapturedAt" },
                descending: new[] { false, true });

            // Carry forward rows from the retired OrdinaryGeeks.Transform module's
            // [transform].[ProgressPhotos] table, preserving IDs so anything that
            // references them externally (R2 object keys, etc.) still resolves.
            // Identity-insert keeps numeric continuity; on fresh DBs the table
            // doesn't exist and the block is skipped.
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM sys.tables t
    JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = 'transform' AND t.name = 'ProgressPhotos'
)
BEGIN
    SET IDENTITY_INSERT [tlife].[ProgressPhotos] ON;

    INSERT INTO [tlife].[ProgressPhotos]
        (ProgressPhotoId, UserId, ObjectKey, ContentType, SizeBytes, Width, Height,
         Pose, BodyweightLbs, Notes, CapturedAt, UploadConfirmed, CreatedAt, UpdatedAt)
    SELECT
        ProgressPhotoId, UserId, ObjectKey, ContentType, SizeBytes, Width, Height,
        Pose, BodyweightLbs, Notes, CapturedAt, UploadConfirmed, CreatedAt, UpdatedAt
    FROM [transform].[ProgressPhotos];

    SET IDENTITY_INSERT [tlife].[ProgressPhotos] OFF;

    DECLARE @maxId BIGINT = (SELECT ISNULL(MAX(ProgressPhotoId), 0) FROM [tlife].[ProgressPhotos]);
    IF @maxId > 0
        DBCC CHECKIDENT ('[tlife].[ProgressPhotos]', RESEED, @maxId);

    DROP TABLE [transform].[ProgressPhotos];
END
");

            // Old EF history table is no longer referenced now that the
            // OrdinaryGeeks.Transform DbContext has been deleted.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.tables WHERE name = '__EFMigrationsHistory_Transform')
    DROP TABLE [__EFMigrationsHistory_Transform];
");

            // Drop the now-empty [transform] schema. SQL Server refuses if any
            // objects remain, so the previous DROP TABLE has to land first.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'transform')
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM sys.objects o
        JOIN sys.schemas s ON o.schema_id = s.schema_id
        WHERE s.name = 'transform'
    )
        EXEC('DROP SCHEMA [transform]');
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Down is best-effort: the Transform schema/table cannot be
            // reconstituted from here because we've already dropped them by
            // the time this migration runs. Down only undoes the tlife-side
            // additions so a developer can roll forward again cleanly.
            migrationBuilder.DropTable(
                name: "DiaryEntries",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "ProgressPhotos",
                schema: "tlife");
        }
    }
}
