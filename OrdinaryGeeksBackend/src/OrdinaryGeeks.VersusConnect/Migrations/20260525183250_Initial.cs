using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.VersusConnect.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "versusconnect");

            migrationBuilder.CreateTable(
                name: "EventRatings",
                schema: "versusconnect",
                columns: table => new
                {
                    EventRatingId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<long>(type: "bigint", nullable: false),
                    RaterUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Stars = table.Column<byte>(type: "tinyint", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventRatings", x => x.EventRatingId);
                });

            migrationBuilder.CreateTable(
                name: "Events",
                schema: "versusconnect",
                columns: table => new
                {
                    EventId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HostUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    GameType = table.Column<byte>(type: "tinyint", nullable: false),
                    GameLabel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Mode = table.Column<byte>(type: "tinyint", nullable: false),
                    VenueName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    StartsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MaxPlayers = table.Column<int>(type: "int", nullable: true),
                    MaxSignups = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Events", x => x.EventId);
                });

            migrationBuilder.CreateTable(
                name: "Friendships",
                schema: "versusconnect",
                columns: table => new
                {
                    FriendshipId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequesterUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AddresseeUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RespondedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Friendships", x => x.FriendshipId);
                });

            migrationBuilder.CreateTable(
                name: "PlayerProfiles",
                schema: "versusconnect",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AvatarObjectKey = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    HomeLatitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    HomeLongitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerProfiles", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "PlayerRatings",
                schema: "versusconnect",
                columns: table => new
                {
                    PlayerRatingId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<long>(type: "bigint", nullable: false),
                    RaterUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    RatedUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Reliability = table.Column<byte>(type: "tinyint", nullable: false),
                    Fun = table.Column<byte>(type: "tinyint", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerRatings", x => x.PlayerRatingId);
                });

            migrationBuilder.CreateTable(
                name: "PlayerReputations",
                schema: "versusconnect",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AvgReliability = table.Column<double>(type: "float", nullable: false),
                    AvgFun = table.Column<double>(type: "float", nullable: false),
                    RatingCount = table.Column<int>(type: "int", nullable: false),
                    EventsHosted = table.Column<int>(type: "int", nullable: false),
                    EventsAttended = table.Column<int>(type: "int", nullable: false),
                    NoShowCount = table.Column<int>(type: "int", nullable: false),
                    LastUpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerReputations", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "PushDevices",
                schema: "versusconnect",
                columns: table => new
                {
                    PushDeviceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Platform = table.Column<byte>(type: "tinyint", nullable: false),
                    PushToken = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AppVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DeviceLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PushDevices", x => x.PushDeviceId);
                });

            migrationBuilder.CreateTable(
                name: "Signups",
                schema: "versusconnect",
                columns: table => new
                {
                    EventSignupId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Signups", x => x.EventSignupId);
                    table.ForeignKey(
                        name: "FK_Signups_Events_EventId",
                        column: x => x.EventId,
                        principalSchema: "versusconnect",
                        principalTable: "Events",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EventRatings_EventId",
                schema: "versusconnect",
                table: "EventRatings",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_EventRatings_EventId_RaterUserId",
                schema: "versusconnect",
                table: "EventRatings",
                columns: new[] { "EventId", "RaterUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Events_HostUserId",
                schema: "versusconnect",
                table: "Events",
                column: "HostUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Events_Latitude_Longitude",
                schema: "versusconnect",
                table: "Events",
                columns: new[] { "Latitude", "Longitude" });

            migrationBuilder.CreateIndex(
                name: "IX_Events_StartsAt",
                schema: "versusconnect",
                table: "Events",
                column: "StartsAt");

            migrationBuilder.CreateIndex(
                name: "IX_Events_Status",
                schema: "versusconnect",
                table: "Events",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Friendships_AddresseeUserId",
                schema: "versusconnect",
                table: "Friendships",
                column: "AddresseeUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Friendships_RequesterUserId_AddresseeUserId",
                schema: "versusconnect",
                table: "Friendships",
                columns: new[] { "RequesterUserId", "AddresseeUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerProfiles_DisplayName",
                schema: "versusconnect",
                table: "PlayerProfiles",
                column: "DisplayName");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerRatings_EventId_RaterUserId_RatedUserId",
                schema: "versusconnect",
                table: "PlayerRatings",
                columns: new[] { "EventId", "RaterUserId", "RatedUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerRatings_RatedUserId",
                schema: "versusconnect",
                table: "PlayerRatings",
                column: "RatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerReputations_AvgReliability",
                schema: "versusconnect",
                table: "PlayerReputations",
                column: "AvgReliability",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_PushDevices_PushToken",
                schema: "versusconnect",
                table: "PushDevices",
                column: "PushToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PushDevices_UserId",
                schema: "versusconnect",
                table: "PushDevices",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Signups_EventId_UserId",
                schema: "versusconnect",
                table: "Signups",
                columns: new[] { "EventId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Signups_UserId",
                schema: "versusconnect",
                table: "Signups",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventRatings",
                schema: "versusconnect");

            migrationBuilder.DropTable(
                name: "Friendships",
                schema: "versusconnect");

            migrationBuilder.DropTable(
                name: "PlayerProfiles",
                schema: "versusconnect");

            migrationBuilder.DropTable(
                name: "PlayerRatings",
                schema: "versusconnect");

            migrationBuilder.DropTable(
                name: "PlayerReputations",
                schema: "versusconnect");

            migrationBuilder.DropTable(
                name: "PushDevices",
                schema: "versusconnect");

            migrationBuilder.DropTable(
                name: "Signups",
                schema: "versusconnect");

            migrationBuilder.DropTable(
                name: "Events",
                schema: "versusconnect");
        }
    }
}
