using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdinaryGeeks.TLife.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tlife");

            migrationBuilder.CreateTable(
                name: "GlobalFoodItems",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Brand = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ServingSize = table.Column<double>(type: "float", nullable: false),
                    ServingUnit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SourceUserFoodItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CuratedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Nutrition_Calories = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_SaturatedFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TransFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PolyFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_MonoFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_CholesterolMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_SodiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalCarbsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_FiberG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalSugarsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_AddedSugarsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_ProteinG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitDPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitCPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitB6Pct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitAPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitB12Pct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitEPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitKPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_CalciumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_IronMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PotassiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_MagnesiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_ZincMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PhosphorusMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_GlutenFree = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_DairyFree = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Vegan = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Vegetarian = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Organic = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_CustomTags = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlobalFoodItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GroceryLists",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MealPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GroceryLists", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MealPlans",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TargetCalories = table.Column<int>(type: "int", nullable: false),
                    TargetProteinG = table.Column<int>(type: "int", nullable: true),
                    TargetCarbsG = table.Column<int>(type: "int", nullable: true),
                    TargetFatG = table.Column<int>(type: "int", nullable: true),
                    DurationDays = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CuratedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MealPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Meals",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Date = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Size = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SizeUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Calories = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TimeEaten = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    FoodItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ServingsConsumed = table.Column<double>(type: "float", nullable: true),
                    Nutrition_Calories = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_SaturatedFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TransFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PolyFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_MonoFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_CholesterolMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_SodiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalCarbsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_FiberG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalSugarsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_AddedSugarsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_ProteinG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitDPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitCPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitB6Pct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitAPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitB12Pct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitEPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitKPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_CalciumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_IronMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PotassiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_MagnesiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_ZincMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PhosphorusMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_GlutenFree = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_DairyFree = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Vegan = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Vegetarian = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Organic = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_CustomTags = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Meals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserFoodItems",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Brand = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ServingSize = table.Column<double>(type: "float", nullable: false),
                    ServingUnit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Nutrition_Calories = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_SaturatedFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TransFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PolyFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_MonoFatG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_CholesterolMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_SodiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalCarbsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_FiberG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_TotalSugarsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_AddedSugarsG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_ProteinG = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitDPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitCPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitB6Pct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitAPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitB12Pct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitEPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_VitKPct = table.Column<double>(type: "float", nullable: true),
                    Nutrition_CalciumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_IronMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PotassiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_MagnesiumMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_ZincMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_PhosphorusMg = table.Column<double>(type: "float", nullable: true),
                    Nutrition_GlutenFree = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_DairyFree = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Vegan = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Vegetarian = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_Organic = table.Column<bool>(type: "bit", nullable: false),
                    Nutrition_CustomTags = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PromotedToGlobal = table.Column<bool>(type: "bit", nullable: false),
                    PromotedGlobalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserFoodItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutSessions",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Date = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GroceryListItems",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GroceryListId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<double>(type: "float", nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    GlobalFoodItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Purchased = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GroceryListItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GroceryListItems_GroceryLists_GroceryListId",
                        column: x => x.GroceryListId,
                        principalSchema: "tlife",
                        principalTable: "GroceryLists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MealPlanDays",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MealPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayNumber = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MealPlanDays", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MealPlanDays_MealPlans_MealPlanId",
                        column: x => x.MealPlanId,
                        principalSchema: "tlife",
                        principalTable: "MealPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserMealPlans",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MealPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartDate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TargetCalories = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserMealPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserMealPlans_MealPlans_MealPlanId",
                        column: x => x.MealPlanId,
                        principalSchema: "tlife",
                        principalTable: "MealPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Exercises",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    WorkoutSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Date = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    WorkoutType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BodyParts = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Sets = table.Column<int>(type: "int", nullable: true),
                    Reps = table.Column<int>(type: "int", nullable: true),
                    Weight = table.Column<double>(type: "float", nullable: true),
                    SetData = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Duration = table.Column<double>(type: "float", nullable: true),
                    Distance = table.Column<double>(type: "float", nullable: true),
                    CaloriesBurned = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PhotoPaths = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsOutdoorRun = table.Column<bool>(type: "bit", nullable: false),
                    GpsRoute = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FormRating = table.Column<int>(type: "int", nullable: true),
                    DifficultyRating = table.Column<int>(type: "int", nullable: true),
                    SpeedRating = table.Column<int>(type: "int", nullable: true),
                    AvgHeartRate = table.Column<int>(type: "int", nullable: true),
                    MaxHeartRate = table.Column<int>(type: "int", nullable: true),
                    FromHealthSync = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exercises", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Exercises_WorkoutSessions_WorkoutSessionId",
                        column: x => x.WorkoutSessionId,
                        principalSchema: "tlife",
                        principalTable: "WorkoutSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "MealPlanItems",
                schema: "tlife",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MealPlanDayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MealSlot = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    GlobalFoodItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<double>(type: "float", nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GroceryCategory = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    PreparationNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SubstituteFoodIds = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SubstitutionNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MealPlanItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MealPlanItems_GlobalFoodItems_GlobalFoodItemId",
                        column: x => x.GlobalFoodItemId,
                        principalSchema: "tlife",
                        principalTable: "GlobalFoodItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_MealPlanItems_MealPlanDays_MealPlanDayId",
                        column: x => x.MealPlanDayId,
                        principalSchema: "tlife",
                        principalTable: "MealPlanDays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_ClientId",
                schema: "tlife",
                table: "Exercises",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_Name",
                schema: "tlife",
                table: "Exercises",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_UserId",
                schema: "tlife",
                table: "Exercises",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_UserId_Date",
                schema: "tlife",
                table: "Exercises",
                columns: new[] { "UserId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_WorkoutSessionId",
                schema: "tlife",
                table: "Exercises",
                column: "WorkoutSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_GlobalFoodItems_IsPublished",
                schema: "tlife",
                table: "GlobalFoodItems",
                column: "IsPublished");

            migrationBuilder.CreateIndex(
                name: "IX_GlobalFoodItems_Name",
                schema: "tlife",
                table: "GlobalFoodItems",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_GlobalFoodItems_SourceUserFoodItemId",
                schema: "tlife",
                table: "GlobalFoodItems",
                column: "SourceUserFoodItemId");

            migrationBuilder.CreateIndex(
                name: "IX_GroceryListItems_GroceryListId",
                schema: "tlife",
                table: "GroceryListItems",
                column: "GroceryListId");

            migrationBuilder.CreateIndex(
                name: "IX_GroceryLists_UserId",
                schema: "tlife",
                table: "GroceryLists",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_MealPlanDays_MealPlanId",
                schema: "tlife",
                table: "MealPlanDays",
                column: "MealPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_MealPlanItems_GlobalFoodItemId",
                schema: "tlife",
                table: "MealPlanItems",
                column: "GlobalFoodItemId");

            migrationBuilder.CreateIndex(
                name: "IX_MealPlanItems_MealPlanDayId",
                schema: "tlife",
                table: "MealPlanItems",
                column: "MealPlanDayId");

            migrationBuilder.CreateIndex(
                name: "IX_MealPlans_Goal",
                schema: "tlife",
                table: "MealPlans",
                column: "Goal");

            migrationBuilder.CreateIndex(
                name: "IX_MealPlans_IsPublished",
                schema: "tlife",
                table: "MealPlans",
                column: "IsPublished");

            migrationBuilder.CreateIndex(
                name: "IX_Meals_ClientId",
                schema: "tlife",
                table: "Meals",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Meals_UserId",
                schema: "tlife",
                table: "Meals",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Meals_UserId_Date",
                schema: "tlife",
                table: "Meals",
                columns: new[] { "UserId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_UserFoodItems_ClientId",
                schema: "tlife",
                table: "UserFoodItems",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_UserFoodItems_UserId",
                schema: "tlife",
                table: "UserFoodItems",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserFoodItems_UserId_Name",
                schema: "tlife",
                table: "UserFoodItems",
                columns: new[] { "UserId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_UserMealPlans_MealPlanId",
                schema: "tlife",
                table: "UserMealPlans",
                column: "MealPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_UserMealPlans_UserId",
                schema: "tlife",
                table: "UserMealPlans",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserMealPlans_UserId_IsActive",
                schema: "tlife",
                table: "UserMealPlans",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutSessions_ClientId",
                schema: "tlife",
                table: "WorkoutSessions",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutSessions_UserId",
                schema: "tlife",
                table: "WorkoutSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutSessions_UserId_Date",
                schema: "tlife",
                table: "WorkoutSessions",
                columns: new[] { "UserId", "Date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Exercises",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "GroceryListItems",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "MealPlanItems",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "Meals",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "UserFoodItems",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "UserMealPlans",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "WorkoutSessions",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "GroceryLists",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "GlobalFoodItems",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "MealPlanDays",
                schema: "tlife");

            migrationBuilder.DropTable(
                name: "MealPlans",
                schema: "tlife");
        }
    }
}
