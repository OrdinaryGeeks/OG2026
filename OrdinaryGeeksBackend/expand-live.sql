IF OBJECT_ID(N'[__EFMigrationsHistory_TLife]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory_TLife] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory_TLife] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    IF SCHEMA_ID(N'tlife') IS NULL EXEC(N'CREATE SCHEMA [tlife];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[GlobalFoodItems] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Brand] nvarchar(200) NOT NULL,
        [ServingSize] float NOT NULL,
        [ServingUnit] nvarchar(50) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [SourceUserFoodItemId] uniqueidentifier NULL,
        [CuratedByUserId] nvarchar(450) NULL,
        [Nutrition_Calories] float NULL,
        [Nutrition_TotalFatG] float NULL,
        [Nutrition_SaturatedFatG] float NULL,
        [Nutrition_TransFatG] float NULL,
        [Nutrition_PolyFatG] float NULL,
        [Nutrition_MonoFatG] float NULL,
        [Nutrition_CholesterolMg] float NULL,
        [Nutrition_SodiumMg] float NULL,
        [Nutrition_TotalCarbsG] float NULL,
        [Nutrition_FiberG] float NULL,
        [Nutrition_TotalSugarsG] float NULL,
        [Nutrition_AddedSugarsG] float NULL,
        [Nutrition_ProteinG] float NULL,
        [Nutrition_VitDPct] float NULL,
        [Nutrition_VitCPct] float NULL,
        [Nutrition_VitB6Pct] float NULL,
        [Nutrition_VitAPct] float NULL,
        [Nutrition_VitB12Pct] float NULL,
        [Nutrition_VitEPct] float NULL,
        [Nutrition_VitKPct] float NULL,
        [Nutrition_CalciumMg] float NULL,
        [Nutrition_IronMg] float NULL,
        [Nutrition_PotassiumMg] float NULL,
        [Nutrition_MagnesiumMg] float NULL,
        [Nutrition_ZincMg] float NULL,
        [Nutrition_PhosphorusMg] float NULL,
        [Nutrition_GlutenFree] bit NOT NULL,
        [Nutrition_DairyFree] bit NOT NULL,
        [Nutrition_Vegan] bit NOT NULL,
        [Nutrition_Vegetarian] bit NOT NULL,
        [Nutrition_Organic] bit NOT NULL,
        [Nutrition_CustomTags] nvarchar(500) NOT NULL,
        [IsPublished] bit NOT NULL,
        CONSTRAINT [PK_GlobalFoodItems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[GroceryLists] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [MealPlanId] uniqueidentifier NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_GroceryLists] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[MealPlans] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Goal] nvarchar(40) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [TargetCalories] int NOT NULL,
        [TargetProteinG] int NULL,
        [TargetCarbsG] int NULL,
        [TargetFatG] int NULL,
        [DurationDays] int NOT NULL,
        [Version] int NOT NULL,
        [CuratedByUserId] nvarchar(450) NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MealPlans] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[Meals] (
        [Id] uniqueidentifier NOT NULL,
        [ClientId] nvarchar(64) NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Date] nvarchar(10) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Size] nvarchar(50) NOT NULL,
        [SizeUnit] nvarchar(20) NOT NULL,
        [Calories] int NULL,
        [Notes] nvarchar(2000) NULL,
        [TimeEaten] nvarchar(20) NULL,
        [FoodItemId] uniqueidentifier NULL,
        [ServingsConsumed] float NULL,
        [Nutrition_Calories] float NULL,
        [Nutrition_TotalFatG] float NULL,
        [Nutrition_SaturatedFatG] float NULL,
        [Nutrition_TransFatG] float NULL,
        [Nutrition_PolyFatG] float NULL,
        [Nutrition_MonoFatG] float NULL,
        [Nutrition_CholesterolMg] float NULL,
        [Nutrition_SodiumMg] float NULL,
        [Nutrition_TotalCarbsG] float NULL,
        [Nutrition_FiberG] float NULL,
        [Nutrition_TotalSugarsG] float NULL,
        [Nutrition_AddedSugarsG] float NULL,
        [Nutrition_ProteinG] float NULL,
        [Nutrition_VitDPct] float NULL,
        [Nutrition_VitCPct] float NULL,
        [Nutrition_VitB6Pct] float NULL,
        [Nutrition_VitAPct] float NULL,
        [Nutrition_VitB12Pct] float NULL,
        [Nutrition_VitEPct] float NULL,
        [Nutrition_VitKPct] float NULL,
        [Nutrition_CalciumMg] float NULL,
        [Nutrition_IronMg] float NULL,
        [Nutrition_PotassiumMg] float NULL,
        [Nutrition_MagnesiumMg] float NULL,
        [Nutrition_ZincMg] float NULL,
        [Nutrition_PhosphorusMg] float NULL,
        [Nutrition_GlutenFree] bit NOT NULL,
        [Nutrition_DairyFree] bit NOT NULL,
        [Nutrition_Vegan] bit NOT NULL,
        [Nutrition_Vegetarian] bit NOT NULL,
        [Nutrition_Organic] bit NOT NULL,
        [Nutrition_CustomTags] nvarchar(500) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Meals] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[UserFoodItems] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Brand] nvarchar(200) NOT NULL,
        [ServingSize] float NOT NULL,
        [ServingUnit] nvarchar(50) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [ClientId] nvarchar(64) NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Nutrition_Calories] float NULL,
        [Nutrition_TotalFatG] float NULL,
        [Nutrition_SaturatedFatG] float NULL,
        [Nutrition_TransFatG] float NULL,
        [Nutrition_PolyFatG] float NULL,
        [Nutrition_MonoFatG] float NULL,
        [Nutrition_CholesterolMg] float NULL,
        [Nutrition_SodiumMg] float NULL,
        [Nutrition_TotalCarbsG] float NULL,
        [Nutrition_FiberG] float NULL,
        [Nutrition_TotalSugarsG] float NULL,
        [Nutrition_AddedSugarsG] float NULL,
        [Nutrition_ProteinG] float NULL,
        [Nutrition_VitDPct] float NULL,
        [Nutrition_VitCPct] float NULL,
        [Nutrition_VitB6Pct] float NULL,
        [Nutrition_VitAPct] float NULL,
        [Nutrition_VitB12Pct] float NULL,
        [Nutrition_VitEPct] float NULL,
        [Nutrition_VitKPct] float NULL,
        [Nutrition_CalciumMg] float NULL,
        [Nutrition_IronMg] float NULL,
        [Nutrition_PotassiumMg] float NULL,
        [Nutrition_MagnesiumMg] float NULL,
        [Nutrition_ZincMg] float NULL,
        [Nutrition_PhosphorusMg] float NULL,
        [Nutrition_GlutenFree] bit NOT NULL,
        [Nutrition_DairyFree] bit NOT NULL,
        [Nutrition_Vegan] bit NOT NULL,
        [Nutrition_Vegetarian] bit NOT NULL,
        [Nutrition_Organic] bit NOT NULL,
        [Nutrition_CustomTags] nvarchar(500) NOT NULL,
        [PromotedToGlobal] bit NOT NULL,
        [PromotedGlobalId] uniqueidentifier NULL,
        CONSTRAINT [PK_UserFoodItems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[WorkoutSessions] (
        [Id] uniqueidentifier NOT NULL,
        [ClientId] nvarchar(64) NULL,
        [Name] nvarchar(200) NOT NULL,
        [Date] nvarchar(10) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_WorkoutSessions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[GroceryListItems] (
        [Id] uniqueidentifier NOT NULL,
        [GroceryListId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Quantity] float NOT NULL,
        [Unit] nvarchar(50) NOT NULL,
        [Category] nvarchar(60) NOT NULL,
        [GlobalFoodItemId] uniqueidentifier NULL,
        [Purchased] bit NOT NULL,
        [Notes] nvarchar(500) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_GroceryListItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GroceryListItems_GroceryLists_GroceryListId] FOREIGN KEY ([GroceryListId]) REFERENCES [tlife].[GroceryLists] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[MealPlanDays] (
        [Id] uniqueidentifier NOT NULL,
        [MealPlanId] uniqueidentifier NOT NULL,
        [DayNumber] int NOT NULL,
        [Label] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_MealPlanDays] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MealPlanDays_MealPlans_MealPlanId] FOREIGN KEY ([MealPlanId]) REFERENCES [tlife].[MealPlans] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[UserMealPlans] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [MealPlanId] uniqueidentifier NOT NULL,
        [StartDate] nvarchar(10) NOT NULL,
        [TargetCalories] int NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_UserMealPlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserMealPlans_MealPlans_MealPlanId] FOREIGN KEY ([MealPlanId]) REFERENCES [tlife].[MealPlans] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[Exercises] (
        [Id] uniqueidentifier NOT NULL,
        [ClientId] nvarchar(64) NULL,
        [WorkoutSessionId] uniqueidentifier NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Date] nvarchar(10) NOT NULL,
        [WorkoutType] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [BodyParts] nvarchar(500) NOT NULL,
        [Sets] int NULL,
        [Reps] int NULL,
        [Weight] float NULL,
        [SetData] nvarchar(max) NULL,
        [Duration] float NULL,
        [Distance] float NULL,
        [CaloriesBurned] int NULL,
        [Notes] nvarchar(2000) NULL,
        [PhotoPaths] nvarchar(max) NULL,
        [IsOutdoorRun] bit NOT NULL,
        [GpsRoute] nvarchar(max) NULL,
        [FormRating] int NULL,
        [DifficultyRating] int NULL,
        [SpeedRating] int NULL,
        [AvgHeartRate] int NULL,
        [MaxHeartRate] int NULL,
        [FromHealthSync] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Exercises] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Exercises_WorkoutSessions_WorkoutSessionId] FOREIGN KEY ([WorkoutSessionId]) REFERENCES [tlife].[WorkoutSessions] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE TABLE [tlife].[MealPlanItems] (
        [Id] uniqueidentifier NOT NULL,
        [MealPlanDayId] uniqueidentifier NOT NULL,
        [MealSlot] nvarchar(40) NOT NULL,
        [SortOrder] int NOT NULL,
        [GlobalFoodItemId] uniqueidentifier NULL,
        [Name] nvarchar(200) NOT NULL,
        [Quantity] float NOT NULL,
        [Unit] nvarchar(50) NOT NULL,
        [GroceryCategory] nvarchar(60) NOT NULL,
        [PreparationNote] nvarchar(500) NULL,
        [SubstituteFoodIds] nvarchar(2000) NOT NULL,
        [SubstitutionNote] nvarchar(500) NULL,
        CONSTRAINT [PK_MealPlanItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MealPlanItems_GlobalFoodItems_GlobalFoodItemId] FOREIGN KEY ([GlobalFoodItemId]) REFERENCES [tlife].[GlobalFoodItems] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_MealPlanItems_MealPlanDays_MealPlanDayId] FOREIGN KEY ([MealPlanDayId]) REFERENCES [tlife].[MealPlanDays] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_Exercises_ClientId] ON [tlife].[Exercises] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_Exercises_Name] ON [tlife].[Exercises] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_Exercises_UserId] ON [tlife].[Exercises] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_Exercises_UserId_Date] ON [tlife].[Exercises] ([UserId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_Exercises_WorkoutSessionId] ON [tlife].[Exercises] ([WorkoutSessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_GlobalFoodItems_IsPublished] ON [tlife].[GlobalFoodItems] ([IsPublished]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_GlobalFoodItems_Name] ON [tlife].[GlobalFoodItems] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_GlobalFoodItems_SourceUserFoodItemId] ON [tlife].[GlobalFoodItems] ([SourceUserFoodItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_GroceryListItems_GroceryListId] ON [tlife].[GroceryListItems] ([GroceryListId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_GroceryLists_UserId] ON [tlife].[GroceryLists] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_MealPlanDays_MealPlanId] ON [tlife].[MealPlanDays] ([MealPlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_MealPlanItems_GlobalFoodItemId] ON [tlife].[MealPlanItems] ([GlobalFoodItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_MealPlanItems_MealPlanDayId] ON [tlife].[MealPlanItems] ([MealPlanDayId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_MealPlans_Goal] ON [tlife].[MealPlans] ([Goal]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_MealPlans_IsPublished] ON [tlife].[MealPlans] ([IsPublished]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_Meals_ClientId] ON [tlife].[Meals] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_Meals_UserId] ON [tlife].[Meals] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_Meals_UserId_Date] ON [tlife].[Meals] ([UserId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_UserFoodItems_ClientId] ON [tlife].[UserFoodItems] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_UserFoodItems_UserId] ON [tlife].[UserFoodItems] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_UserFoodItems_UserId_Name] ON [tlife].[UserFoodItems] ([UserId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_UserMealPlans_MealPlanId] ON [tlife].[UserMealPlans] ([MealPlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_UserMealPlans_UserId] ON [tlife].[UserMealPlans] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_UserMealPlans_UserId_IsActive] ON [tlife].[UserMealPlans] ([UserId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_WorkoutSessions_ClientId] ON [tlife].[WorkoutSessions] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_WorkoutSessions_UserId] ON [tlife].[WorkoutSessions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    CREATE INDEX [IX_WorkoutSessions_UserId_Date] ON [tlife].[WorkoutSessions] ([UserId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260513030520_Initial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260513030520_Initial', N'9.0.0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519140000_AddDeviceRegistrations'
)
BEGIN
    CREATE TABLE [tlife].[DeviceRegistrations] (
        [Id] uniqueidentifier NOT NULL DEFAULT (NEWID()),
        [UserId] nvarchar(450) NOT NULL,
        [FcmToken] nvarchar(400) NOT NULL,
        [Platform] nvarchar(16) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [LastSeenAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_DeviceRegistrations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519140000_AddDeviceRegistrations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DeviceRegistrations_FcmToken] ON [tlife].[DeviceRegistrations] ([FcmToken]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519140000_AddDeviceRegistrations'
)
BEGIN
    CREATE INDEX [IX_DeviceRegistrations_UserId] ON [tlife].[DeviceRegistrations] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519140000_AddDeviceRegistrations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260519140000_AddDeviceRegistrations', N'9.0.0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[GroupChatMessages] (
        [Id] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [AuthorId] nvarchar(450) NOT NULL,
        [AuthorDisplayName] nvarchar(120) NULL,
        [Body] nvarchar(2000) NOT NULL,
        [IsRemoved] bit NOT NULL,
        [SentAt] datetime2 NOT NULL,
        CONSTRAINT [PK_GroupChatMessages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[GroupJoinRequests] (
        [Id] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Message] nvarchar(500) NULL,
        [Status] nvarchar(20) NOT NULL,
        [RequestedAt] datetime2 NOT NULL,
        [DecidedAt] datetime2 NULL,
        [DecidedByUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_GroupJoinRequests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[GroupPostCheers] (
        [Id] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_GroupPostCheers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[GroupPostComments] (
        [Id] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [AuthorId] nvarchar(450) NOT NULL,
        [AuthorDisplayName] nvarchar(120) NULL,
        [Body] nvarchar(2000) NOT NULL,
        [IsRemoved] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_GroupPostComments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[GroupPosts] (
        [Id] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [AuthorId] nvarchar(450) NOT NULL,
        [AuthorDisplayName] nvarchar(120) NULL,
        [Body] nvarchar(4000) NOT NULL,
        [WeightLbs] decimal(6,2) NULL,
        [Mood] nvarchar(20) NULL,
        [EatingTag] nvarchar(20) NULL,
        [CommentCount] int NOT NULL,
        [CheerCount] int NOT NULL,
        [IsRemoved] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_GroupPosts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[GroupReports] (
        [Id] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [ReporterId] nvarchar(450) NOT NULL,
        [TargetType] nvarchar(20) NOT NULL,
        [TargetId] uniqueidentifier NULL,
        [TargetUserId] nvarchar(450) NULL,
        [Reason] nvarchar(40) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ResolvedAt] datetime2 NULL,
        [ResolvedByUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_GroupReports] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[Groups] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Privacy] nvarchar(20) NOT NULL,
        [OwnerId] nvarchar(450) NOT NULL,
        [Focus] nvarchar(60) NOT NULL,
        [MemberCount] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Groups] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[UserBlocks] (
        [Id] uniqueidentifier NOT NULL,
        [BlockerId] nvarchar(450) NOT NULL,
        [BlockedId] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_UserBlocks] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE TABLE [tlife].[GroupMemberships] (
        [Id] uniqueidentifier NOT NULL,
        [GroupId] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        [JoinedAt] datetime2 NOT NULL,
        [DisplayName] nvarchar(120) NULL,
        CONSTRAINT [PK_GroupMemberships] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GroupMemberships_Groups_GroupId] FOREIGN KEY ([GroupId]) REFERENCES [tlife].[Groups] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupChatMessages_GroupId] ON [tlife].[GroupChatMessages] ([GroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupChatMessages_GroupId_SentAt] ON [tlife].[GroupChatMessages] ([GroupId], [SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupJoinRequests_GroupId] ON [tlife].[GroupJoinRequests] ([GroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupJoinRequests_GroupId_UserId_Status] ON [tlife].[GroupJoinRequests] ([GroupId], [UserId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupJoinRequests_UserId] ON [tlife].[GroupJoinRequests] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GroupMemberships_GroupId_UserId] ON [tlife].[GroupMemberships] ([GroupId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupMemberships_UserId] ON [tlife].[GroupMemberships] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GroupPostCheers_PostId_UserId] ON [tlife].[GroupPostCheers] ([PostId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupPostComments_PostId] ON [tlife].[GroupPostComments] ([PostId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupPostComments_PostId_CreatedAt] ON [tlife].[GroupPostComments] ([PostId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupPosts_AuthorId] ON [tlife].[GroupPosts] ([AuthorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupPosts_GroupId] ON [tlife].[GroupPosts] ([GroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupPosts_GroupId_CreatedAt] ON [tlife].[GroupPosts] ([GroupId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupReports_GroupId] ON [tlife].[GroupReports] ([GroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupReports_Status] ON [tlife].[GroupReports] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_GroupReports_TargetType_TargetId] ON [tlife].[GroupReports] ([TargetType], [TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_Groups_Focus] ON [tlife].[Groups] ([Focus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_Groups_OwnerId] ON [tlife].[Groups] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_Groups_Privacy] ON [tlife].[Groups] ([Privacy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE INDEX [IX_UserBlocks_BlockerId] ON [tlife].[UserBlocks] ([BlockerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UserBlocks_BlockerId_BlockedId] ON [tlife].[UserBlocks] ([BlockerId], [BlockedId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519150000_AddAccountabilityGroups'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260519150000_AddAccountabilityGroups', N'9.0.0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE TABLE [tlife].[SteepleTraditions] (
        [Id] uniqueidentifier NOT NULL,
        [Slug] nvarchar(40) NOT NULL,
        [Name] nvarchar(80) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Color] nvarchar(16) NOT NULL,
        [TeacherNote] nvarchar(1000) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SteepleTraditions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE TABLE [tlife].[SteepleTracks] (
        [Id] uniqueidentifier NOT NULL,
        [TraditionId] uniqueidentifier NOT NULL,
        [Slug] nvarchar(80) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Level] nvarchar(20) NOT NULL,
        [DurationDays] int NOT NULL,
        [SourceAttribution] nvarchar(500) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SteepleTracks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SteepleTracks_SteepleTraditions_TraditionId] FOREIGN KEY ([TraditionId]) REFERENCES [tlife].[SteepleTraditions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE TABLE [tlife].[SteepleEnrollments] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [TrackId] uniqueidentifier NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_SteepleEnrollments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SteepleEnrollments_SteepleTracks_TrackId] FOREIGN KEY ([TrackId]) REFERENCES [tlife].[SteepleTracks] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE TABLE [tlife].[SteepleLessons] (
        [Id] uniqueidentifier NOT NULL,
        [TrackId] uniqueidentifier NOT NULL,
        [DayNumber] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [SourceReference] nvarchar(120) NOT NULL,
        [SourceText] nvarchar(max) NOT NULL,
        [Context] nvarchar(2000) NOT NULL,
        [ReflectionPrompt] nvarchar(1000) NOT NULL,
        [Practice] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SteepleLessons] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SteepleLessons_SteepleTracks_TrackId] FOREIGN KEY ([TrackId]) REFERENCES [tlife].[SteepleTracks] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE TABLE [tlife].[SteepleLessonProgress] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [LessonId] uniqueidentifier NOT NULL,
        [TrackId] uniqueidentifier NOT NULL,
        [Reflection] nvarchar(max) NULL,
        [CompletedAt] datetime2 NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SteepleLessonProgress] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SteepleTraditions_Slug] ON [tlife].[SteepleTraditions] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE INDEX [IX_SteepleTracks_IsPublished] ON [tlife].[SteepleTracks] ([IsPublished]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE INDEX [IX_SteepleTracks_TraditionId] ON [tlife].[SteepleTracks] ([TraditionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SteepleTracks_TraditionId_Slug] ON [tlife].[SteepleTracks] ([TraditionId], [Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE INDEX [IX_SteepleEnrollments_TrackId] ON [tlife].[SteepleEnrollments] ([TrackId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE INDEX [IX_SteepleEnrollments_UserId] ON [tlife].[SteepleEnrollments] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE INDEX [IX_SteepleEnrollments_UserId_IsActive] ON [tlife].[SteepleEnrollments] ([UserId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE INDEX [IX_SteepleEnrollments_UserId_TrackId] ON [tlife].[SteepleEnrollments] ([UserId], [TrackId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE INDEX [IX_SteepleLessons_TrackId] ON [tlife].[SteepleLessons] ([TrackId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SteepleLessons_TrackId_DayNumber] ON [tlife].[SteepleLessons] ([TrackId], [DayNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SteepleLessonProgress_UserId_LessonId] ON [tlife].[SteepleLessonProgress] ([UserId], [LessonId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    CREATE INDEX [IX_SteepleLessonProgress_UserId_TrackId] ON [tlife].[SteepleLessonProgress] ([UserId], [TrackId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519160000_AddSteeple'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260519160000_AddSteeple', N'9.0.0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE TABLE [tlife].[MindBrainTeasers] (
        [Id] uniqueidentifier NOT NULL,
        [Category] nvarchar(20) NOT NULL,
        [Question] nvarchar(2000) NOT NULL,
        [Answer] nvarchar(2000) NOT NULL,
        [Hint] nvarchar(1000) NULL,
        [Difficulty] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MindBrainTeasers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE TABLE [tlife].[MindCompletions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [GameType] nvarchar(20) NOT NULL,
        [SourceId] uniqueidentifier NOT NULL,
        [DurationMs] int NULL,
        [RevealedAnswer] bit NOT NULL,
        [GotIt] bit NOT NULL,
        [CompletedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MindCompletions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE TABLE [tlife].[MindWordLists] (
        [Id] uniqueidentifier NOT NULL,
        [Slug] nvarchar(80) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [Category] nvarchar(40) NOT NULL,
        [Words] nvarchar(2000) NOT NULL,
        [IsPublished] bit NOT NULL,
        [SortOrder] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MindWordLists] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE INDEX [IX_MindBrainTeasers_Category] ON [tlife].[MindBrainTeasers] ([Category]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE INDEX [IX_MindBrainTeasers_IsPublished] ON [tlife].[MindBrainTeasers] ([IsPublished]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE INDEX [IX_MindCompletions_UserId] ON [tlife].[MindCompletions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE INDEX [IX_MindCompletions_UserId_CompletedAt] ON [tlife].[MindCompletions] ([UserId], [CompletedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE INDEX [IX_MindCompletions_UserId_GameType] ON [tlife].[MindCompletions] ([UserId], [GameType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE INDEX [IX_MindWordLists_Category] ON [tlife].[MindWordLists] ([Category]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE INDEX [IX_MindWordLists_IsPublished] ON [tlife].[MindWordLists] ([IsPublished]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MindWordLists_Slug] ON [tlife].[MindWordLists] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519170000_AddMindChallenges'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260519170000_AddMindChallenges', N'9.0.0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE TABLE [tlife].[CrosswordCompletions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [PuzzleId] uniqueidentifier NOT NULL,
        [BestDurationMs] int NULL,
        [Attempts] int NOT NULL,
        [FirstCompletedAt] datetime2 NOT NULL,
        [LastCompletedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CrosswordCompletions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE TABLE [tlife].[CrosswordPuzzles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [Category] nvarchar(60) NOT NULL,
        [Difficulty] int NOT NULL,
        [GridSize] int NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CrosswordPuzzles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE TABLE [tlife].[CrosswordEntries] (
        [Id] uniqueidentifier NOT NULL,
        [PuzzleId] uniqueidentifier NOT NULL,
        [Answer] nvarchar(60) NOT NULL,
        [Clue] nvarchar(500) NOT NULL,
        [StartRow] int NOT NULL,
        [StartCol] int NOT NULL,
        [Direction] nvarchar(10) NOT NULL,
        [Number] int NOT NULL,
        CONSTRAINT [PK_CrosswordEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CrosswordEntries_CrosswordPuzzles_PuzzleId] FOREIGN KEY ([PuzzleId]) REFERENCES [tlife].[CrosswordPuzzles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE INDEX [IX_CrosswordCompletions_UserId] ON [tlife].[CrosswordCompletions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrosswordCompletions_UserId_PuzzleId] ON [tlife].[CrosswordCompletions] ([UserId], [PuzzleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE INDEX [IX_CrosswordEntries_PuzzleId] ON [tlife].[CrosswordEntries] ([PuzzleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrosswordEntries_PuzzleId_Number_Direction] ON [tlife].[CrosswordEntries] ([PuzzleId], [Number], [Direction]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE INDEX [IX_CrosswordPuzzles_Category] ON [tlife].[CrosswordPuzzles] ([Category]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE INDEX [IX_CrosswordPuzzles_CreatedByUserId] ON [tlife].[CrosswordPuzzles] ([CreatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    CREATE INDEX [IX_CrosswordPuzzles_IsPublished] ON [tlife].[CrosswordPuzzles] ([IsPublished]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519180000_AddCrosswords'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260519180000_AddCrosswords', N'9.0.0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519190000_AddCrosswordDrafts'
)
BEGIN
    CREATE TABLE [tlife].[CrosswordDrafts] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [PuzzleId] uniqueidentifier NOT NULL,
        [CellsJson] nvarchar(max) NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CrosswordDrafts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519190000_AddCrosswordDrafts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrosswordDrafts_UserId_PuzzleId] ON [tlife].[CrosswordDrafts] ([UserId], [PuzzleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519190000_AddCrosswordDrafts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260519190000_AddCrosswordDrafts', N'9.0.0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519200000_AddHintsAndRevealedCells'
)
BEGIN
    ALTER TABLE [tlife].[CrosswordDrafts] ADD [HintsUsed] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519200000_AddHintsAndRevealedCells'
)
BEGIN
    ALTER TABLE [tlife].[CrosswordDrafts] ADD [RevealedCellsJson] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260519200000_AddHintsAndRevealedCells'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260519200000_AddHintsAndRevealedCells', N'9.0.0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260522034333_AddLiveWorkoutSessions'
)
BEGIN
    CREATE TABLE [tlife].[LiveWorkoutSessions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [ExerciseName] nvarchar(80) NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [EndedAt] datetime2 NULL,
        [LastCalories] int NOT NULL,
        [LastSampleAt] datetime2 NULL,
        [FinalizedExerciseEntryId] uniqueidentifier NULL,
        CONSTRAINT [PK_LiveWorkoutSessions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260522034333_AddLiveWorkoutSessions'
)
BEGIN
    CREATE INDEX [IX_LiveWorkoutSessions_UserId] ON [tlife].[LiveWorkoutSessions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260522034333_AddLiveWorkoutSessions'
)
BEGIN
    CREATE INDEX [IX_LiveWorkoutSessions_UserId_EndedAt] ON [tlife].[LiveWorkoutSessions] ([UserId], [EndedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory_TLife]
    WHERE [MigrationId] = N'20260522034333_AddLiveWorkoutSessions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory_TLife] ([MigrationId], [ProductVersion])
    VALUES (N'20260522034333_AddLiveWorkoutSessions', N'9.0.0');
END;

COMMIT;
GO

