using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.PriceProof.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "priceproof");

            migrationBuilder.CreateTable(
                name: "FakeSaleFlags",
                schema: "priceproof",
                columns: table => new
                {
                    FlagId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PriceEntryId = table.Column<long>(type: "bigint", nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    FlagType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Verdict = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TrueDiscountPct = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    AdvertisedDiscountPct = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: true),
                    Detail = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DetectedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FakeSaleFlags", x => x.FlagId);
                });

            migrationBuilder.CreateTable(
                name: "Items",
                schema: "priceproof",
                columns: table => new
                {
                    ItemId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CanonicalName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Brand = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Barcode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Sku = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DefaultImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IsPublic = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Slug = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.ItemId);
                });

            migrationBuilder.CreateTable(
                name: "NotificationDevices",
                schema: "priceproof",
                columns: table => new
                {
                    DeviceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Platform = table.Column<byte>(type: "tinyint", nullable: false),
                    PushToken = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DeviceLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AppVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationDevices", x => x.DeviceId);
                });

            migrationBuilder.CreateTable(
                name: "NotificationEvents",
                schema: "priceproof",
                columns: table => new
                {
                    NotificationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: true),
                    WatchlistId = table.Column<long>(type: "bigint", nullable: true),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DeepLinkSlug = table.Column<string>(type: "nvarchar(350)", maxLength: 350, nullable: true),
                    DeliveredCount = table.Column<int>(type: "int", nullable: false),
                    FailedCount = table.Column<int>(type: "int", nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationEvents", x => x.NotificationId);
                });

            migrationBuilder.CreateTable(
                name: "PriceEntryReports",
                schema: "priceproof",
                columns: table => new
                {
                    ReportId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PriceEntryId = table.Column<long>(type: "bigint", nullable: false),
                    ReportedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceEntryReports", x => x.ReportId);
                });

            migrationBuilder.CreateTable(
                name: "Retailers",
                schema: "priceproof",
                columns: table => new
                {
                    RetailerId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Domain = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Retailers", x => x.RetailerId);
                });

            migrationBuilder.CreateTable(
                name: "SaleEvents",
                schema: "priceproof",
                columns: table => new
                {
                    SaleEventId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Region = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleEvents", x => x.SaleEventId);
                });

            migrationBuilder.CreateTable(
                name: "UserReputations",
                schema: "priceproof",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    SubmissionCount = table.Column<int>(type: "int", nullable: false),
                    AcceptedCount = table.Column<int>(type: "int", nullable: false),
                    RejectedCount = table.Column<int>(type: "int", nullable: false),
                    UpheldReportCount = table.Column<int>(type: "int", nullable: false),
                    Tier = table.Column<byte>(type: "tinyint", nullable: false),
                    LastUpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserReputations", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "ItemPriceAnalyses",
                schema: "priceproof",
                columns: table => new
                {
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    AllTimeLowPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    AllTimeHighPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    Median90DayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    Mean90DayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    StdDev90DayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    CurrentLowestPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    LastObservedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TotalEntries = table.Column<int>(type: "int", nullable: false),
                    LastAnalyzedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemPriceAnalyses", x => x.ItemId);
                    table.ForeignKey(
                        name: "FK_ItemPriceAnalyses_Items_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "priceproof",
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Watchlists",
                schema: "priceproof",
                columns: table => new
                {
                    WatchlistId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    TargetPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    AlertOnAnyRealLow = table.Column<bool>(type: "bit", nullable: false),
                    AlertOnGenuineDeal = table.Column<bool>(type: "bit", nullable: false),
                    AlertOnFakeSale = table.Column<bool>(type: "bit", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LastAlertedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Watchlists", x => x.WatchlistId);
                    table.ForeignKey(
                        name: "FK_Watchlists_Items_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "priceproof",
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sources",
                schema: "priceproof",
                columns: table => new
                {
                    SourceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RetailerId = table.Column<int>(type: "int", nullable: false),
                    SourceType = table.Column<byte>(type: "tinyint", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    StoreLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AddressLine = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Region = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PostalCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sources", x => x.SourceId);
                    table.ForeignKey(
                        name: "FK_Sources_Retailers_RetailerId",
                        column: x => x.RetailerId,
                        principalSchema: "priceproof",
                        principalTable: "Retailers",
                        principalColumn: "RetailerId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PriceEntries",
                schema: "priceproof",
                columns: table => new
                {
                    PriceEntryId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    SourceId = table.Column<long>(type: "bigint", nullable: false),
                    SubmittedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    OriginalPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    IsAdvertisedSale = table.Column<bool>(type: "bit", nullable: false),
                    SaleLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    InStock = table.Column<bool>(type: "bit", nullable: true),
                    ObservedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LocalPhotoRef = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PhotoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PhotoIsPublic = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    SubmitterReputation = table.Column<int>(type: "int", nullable: false),
                    ReportCount = table.Column<int>(type: "int", nullable: false),
                    OutlierFlag = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceEntries", x => x.PriceEntryId);
                    table.ForeignKey(
                        name: "FK_PriceEntries_Items_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "priceproof",
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PriceEntries_Sources_SourceId",
                        column: x => x.SourceId,
                        principalSchema: "priceproof",
                        principalTable: "Sources",
                        principalColumn: "SourceId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScrapeTargets",
                schema: "priceproof",
                columns: table => new
                {
                    ScrapeTargetId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    SourceId = table.Column<long>(type: "bigint", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    IntervalMinutes = table.Column<int>(type: "int", nullable: false),
                    NextRunAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastRunAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ConsecutiveFailures = table.Column<int>(type: "int", nullable: false),
                    ParserStrategy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PriceSelector = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapeTargets", x => x.ScrapeTargetId);
                    table.ForeignKey(
                        name: "FK_ScrapeTargets_Items_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "priceproof",
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ScrapeTargets_Sources_SourceId",
                        column: x => x.SourceId,
                        principalSchema: "priceproof",
                        principalTable: "Sources",
                        principalColumn: "SourceId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FakeSaleFlags_ItemId",
                schema: "priceproof",
                table: "FakeSaleFlags",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_FakeSaleFlags_PriceEntryId",
                schema: "priceproof",
                table: "FakeSaleFlags",
                column: "PriceEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_Barcode",
                schema: "priceproof",
                table: "Items",
                column: "Barcode");

            migrationBuilder.CreateIndex(
                name: "IX_Items_Category",
                schema: "priceproof",
                table: "Items",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_Items_Slug",
                schema: "priceproof",
                table: "Items",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDevices_PushToken",
                schema: "priceproof",
                table: "NotificationDevices",
                column: "PushToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDevices_UserId",
                schema: "priceproof",
                table: "NotificationDevices",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationEvents_ItemId",
                schema: "priceproof",
                table: "NotificationEvents",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationEvents_UserId_SentAt",
                schema: "priceproof",
                table: "NotificationEvents",
                columns: new[] { "UserId", "SentAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_PriceEntries_ItemId_ObservedAt",
                schema: "priceproof",
                table: "PriceEntries",
                columns: new[] { "ItemId", "ObservedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_PriceEntries_SourceId",
                schema: "priceproof",
                table: "PriceEntries",
                column: "SourceId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceEntries_Status",
                schema: "priceproof",
                table: "PriceEntries",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PriceEntries_SubmittedByUserId",
                schema: "priceproof",
                table: "PriceEntries",
                column: "SubmittedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceEntryReports_PriceEntryId",
                schema: "priceproof",
                table: "PriceEntryReports",
                column: "PriceEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceEntryReports_Status",
                schema: "priceproof",
                table: "PriceEntryReports",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Retailers_Domain",
                schema: "priceproof",
                table: "Retailers",
                column: "Domain");

            migrationBuilder.CreateIndex(
                name: "IX_Retailers_NormalizedName",
                schema: "priceproof",
                table: "Retailers",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SaleEvents_StartDate_EndDate",
                schema: "priceproof",
                table: "SaleEvents",
                columns: new[] { "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ScrapeTargets_ItemId",
                schema: "priceproof",
                table: "ScrapeTargets",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ScrapeTargets_NextRunAt_Enabled",
                schema: "priceproof",
                table: "ScrapeTargets",
                columns: new[] { "NextRunAt", "Enabled" });

            migrationBuilder.CreateIndex(
                name: "IX_ScrapeTargets_SourceId",
                schema: "priceproof",
                table: "ScrapeTargets",
                column: "SourceId");

            migrationBuilder.CreateIndex(
                name: "IX_Sources_Latitude_Longitude",
                schema: "priceproof",
                table: "Sources",
                columns: new[] { "Latitude", "Longitude" });

            migrationBuilder.CreateIndex(
                name: "IX_Sources_RetailerId",
                schema: "priceproof",
                table: "Sources",
                column: "RetailerId");

            migrationBuilder.CreateIndex(
                name: "IX_UserReputations_Score",
                schema: "priceproof",
                table: "UserReputations",
                column: "Score",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Watchlists_ItemId",
                schema: "priceproof",
                table: "Watchlists",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Watchlists_UserId",
                schema: "priceproof",
                table: "Watchlists",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Watchlists_UserId_ItemId",
                schema: "priceproof",
                table: "Watchlists",
                columns: new[] { "UserId", "ItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FakeSaleFlags",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "ItemPriceAnalyses",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "NotificationDevices",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "NotificationEvents",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "PriceEntries",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "PriceEntryReports",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "SaleEvents",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "ScrapeTargets",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "UserReputations",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "Watchlists",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "Sources",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "Items",
                schema: "priceproof");

            migrationBuilder.DropTable(
                name: "Retailers",
                schema: "priceproof");
        }
    }
}
