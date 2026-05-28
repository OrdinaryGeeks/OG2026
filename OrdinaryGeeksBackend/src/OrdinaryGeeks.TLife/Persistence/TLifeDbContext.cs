using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Persistence;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Persistence;

public class TLifeDbContext : DbContext
{
    public TLifeDbContext(DbContextOptions<TLifeDbContext> options) : base(options) { }

    public DbSet<UserFoodItem> UserFoodItems => Set<UserFoodItem>();
    public DbSet<GlobalFoodItem> GlobalFoodItems => Set<GlobalFoodItem>();
    public DbSet<WorkoutSession> WorkoutSessions => Set<WorkoutSession>();
    public DbSet<ExerciseEntry> Exercises => Set<ExerciseEntry>();
    public DbSet<LiveWorkoutSession> LiveWorkoutSessions => Set<LiveWorkoutSession>();
    public DbSet<LiveExerciseSegment> LiveExerciseSegments => Set<LiveExerciseSegment>();
    public DbSet<MealEntry> Meals => Set<MealEntry>();
    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<MealPlanDay> MealPlanDays => Set<MealPlanDay>();
    public DbSet<MealPlanItem> MealPlanItems => Set<MealPlanItem>();
    public DbSet<UserMealPlan> UserMealPlans => Set<UserMealPlan>();
    public DbSet<GroceryList> GroceryLists => Set<GroceryList>();
    public DbSet<GroceryListItem> GroceryListItems => Set<GroceryListItem>();
    public DbSet<DeviceRegistration> DeviceRegistrations => Set<DeviceRegistration>();

    public DbSet<AccountabilityGroup> Groups => Set<AccountabilityGroup>();
    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();
    public DbSet<GroupJoinRequest> GroupJoinRequests => Set<GroupJoinRequest>();
    public DbSet<GroupPost> GroupPosts => Set<GroupPost>();
    public DbSet<GroupPostComment> GroupPostComments => Set<GroupPostComment>();
    public DbSet<GroupPostCheer> GroupPostCheers => Set<GroupPostCheer>();
    public DbSet<GroupChatMessage> GroupChatMessages => Set<GroupChatMessage>();
    public DbSet<GroupReport> GroupReports => Set<GroupReport>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();

    public DbSet<SteepleTradition> SteepleTraditions => Set<SteepleTradition>();
    public DbSet<SteepleTrack> SteepleTracks => Set<SteepleTrack>();
    public DbSet<SteepleLesson> SteepleLessons => Set<SteepleLesson>();
    public DbSet<SteepleEnrollment> SteepleEnrollments => Set<SteepleEnrollment>();
    public DbSet<SteepleLessonProgress> SteepleLessonProgress => Set<SteepleLessonProgress>();

    public DbSet<MindWordList> MindWordLists => Set<MindWordList>();
    public DbSet<MindBrainTeaser> MindBrainTeasers => Set<MindBrainTeaser>();
    public DbSet<MindCompletion> MindCompletions => Set<MindCompletion>();
    public DbSet<CrosswordPuzzle> CrosswordPuzzles => Set<CrosswordPuzzle>();
    public DbSet<CrosswordEntry> CrosswordEntries => Set<CrosswordEntry>();
    public DbSet<CrosswordCompletion> CrosswordCompletions => Set<CrosswordCompletion>();
    public DbSet<CrosswordDraft> CrosswordDrafts => Set<CrosswordDraft>();

    public DbSet<ProgressPhoto> ProgressPhotos => Set<ProgressPhoto>();
    public DbSet<DiaryEntry> DiaryEntries => Set<DiaryEntry>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema(SchemaConstants.TLife);

        b.Entity<UserFoodItem>(e =>
        {
            e.OwnsOne(x => x.Nutrition);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.UserId, x.Name });
            e.HasIndex(x => x.ClientId);
        });

        b.Entity<GlobalFoodItem>(e =>
        {
            e.OwnsOne(x => x.Nutrition);
            e.HasIndex(x => x.Name);
            e.HasIndex(x => x.IsPublished);
            e.HasIndex(x => x.SourceUserFoodItemId);
        });

        b.Entity<WorkoutSession>(e =>
        {
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.UserId, x.Date });
            e.HasIndex(x => x.ClientId);
            e.HasMany(x => x.Exercises)
             .WithOne(x => x.WorkoutSession!)
             .HasForeignKey(x => x.WorkoutSessionId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<ExerciseEntry>(e =>
        {
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.UserId, x.Date });
            e.HasIndex(x => x.ClientId);
            e.HasIndex(x => x.Name);
        });

        b.Entity<LiveWorkoutSession>(e =>
        {
            e.HasIndex(x => x.UserId);
            // Lookup for "is there an active session for this user?" — the
            // GET /active endpoint pages off this.
            e.HasIndex(x => new { x.UserId, x.EndedAt });
            e.HasMany(x => x.Segments)
             .WithOne(x => x.Session!)
             .HasForeignKey(x => x.LiveWorkoutSessionId)
             .OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.AvgHeartRate);
        });

        b.Entity<LiveExerciseSegment>(e =>
        {
            e.HasIndex(x => x.LiveWorkoutSessionId);
            e.Ignore(x => x.CaloriesBurned);
            e.Ignore(x => x.AvgHeartRate);
        });

        b.Entity<MealEntry>(e =>
        {
            e.OwnsOne(x => x.Nutrition);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.UserId, x.Date });
            e.HasIndex(x => x.ClientId);
        });

        b.Entity<MealPlan>(e =>
        {
            e.HasIndex(x => x.Goal);
            e.HasIndex(x => x.IsPublished);
            e.HasMany(x => x.Days)
             .WithOne(x => x.MealPlan!)
             .HasForeignKey(x => x.MealPlanId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<MealPlanDay>(e =>
        {
            e.HasIndex(x => x.MealPlanId);
            e.HasMany(x => x.Items)
             .WithOne(x => x.MealPlanDay!)
             .HasForeignKey(x => x.MealPlanDayId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<MealPlanItem>(e =>
        {
            e.HasIndex(x => x.MealPlanDayId);
            e.HasOne(x => x.GlobalFoodItem)
             .WithMany()
             .HasForeignKey(x => x.GlobalFoodItemId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<UserMealPlan>(e =>
        {
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.UserId, x.IsActive });
            e.HasOne(x => x.MealPlan)
             .WithMany()
             .HasForeignKey(x => x.MealPlanId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GroceryList>(e =>
        {
            e.HasIndex(x => x.UserId);
            e.HasMany(x => x.Items)
             .WithOne(x => x.GroceryList!)
             .HasForeignKey(x => x.GroceryListId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GroceryListItem>(e =>
        {
            e.HasIndex(x => x.GroceryListId);
        });

        b.Entity<DeviceRegistration>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWID()");
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.FcmToken).HasMaxLength(400).IsRequired();
            e.Property(x => x.Platform).HasMaxLength(16).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.LastSeenAt).HasDefaultValueSql("SYSUTCDATETIME()");
            // Unique on FcmToken — the same physical device shouldn't appear
            // twice in the table; re-registering rebinds the existing row's
            // UserId rather than creating a duplicate. Matches the Atelier
            // pattern exactly so the push service's lookup logic is uniform.
            e.HasIndex(x => x.FcmToken).IsUnique();
            e.HasIndex(x => x.UserId);
        });

        b.Entity<AccountabilityGroup>(e =>
        {
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.Privacy);
            e.HasIndex(x => x.Focus);
            e.HasMany(x => x.Members)
             .WithOne(x => x.Group!)
             .HasForeignKey(x => x.GroupId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GroupMembership>(e =>
        {
            e.HasIndex(x => x.UserId);
            // One membership row per (group, user). Re-joining a left group
            // reuses the same row rather than appending duplicates.
            e.HasIndex(x => new { x.GroupId, x.UserId }).IsUnique();
        });

        b.Entity<GroupJoinRequest>(e =>
        {
            e.HasIndex(x => x.GroupId);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.GroupId, x.UserId, x.Status });
        });

        b.Entity<GroupPost>(e =>
        {
            e.HasIndex(x => x.GroupId);
            e.HasIndex(x => new { x.GroupId, x.CreatedAt });
            e.HasIndex(x => x.AuthorId);
            e.Property(x => x.WeightLbs).HasPrecision(6, 2);
        });

        b.Entity<GroupPostComment>(e =>
        {
            e.HasIndex(x => x.PostId);
            e.HasIndex(x => new { x.PostId, x.CreatedAt });
        });

        b.Entity<GroupPostCheer>(e =>
        {
            // One cheer per user per post. The unique index is the
            // source of truth that keeps CheerCount honest under races.
            e.HasIndex(x => new { x.PostId, x.UserId }).IsUnique();
        });

        b.Entity<GroupChatMessage>(e =>
        {
            e.HasIndex(x => x.GroupId);
            e.HasIndex(x => new { x.GroupId, x.SentAt });
        });

        b.Entity<GroupReport>(e =>
        {
            e.HasIndex(x => x.GroupId);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => new { x.TargetType, x.TargetId });
        });

        b.Entity<UserBlock>(e =>
        {
            e.HasIndex(x => x.BlockerId);
            e.HasIndex(x => new { x.BlockerId, x.BlockedId }).IsUnique();
        });

        b.Entity<SteepleTradition>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasMany(x => x.Tracks)
             .WithOne(x => x.Tradition!)
             .HasForeignKey(x => x.TraditionId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<SteepleTrack>(e =>
        {
            e.HasIndex(x => x.TraditionId);
            e.HasIndex(x => new { x.TraditionId, x.Slug }).IsUnique();
            e.HasIndex(x => x.IsPublished);
            e.HasMany(x => x.Lessons)
             .WithOne(x => x.Track!)
             .HasForeignKey(x => x.TrackId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<SteepleLesson>(e =>
        {
            e.HasIndex(x => x.TrackId);
            e.HasIndex(x => new { x.TrackId, x.DayNumber }).IsUnique();
        });

        b.Entity<SteepleEnrollment>(e =>
        {
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.UserId, x.IsActive });
            // One active enrollment per (user, track). Re-enrolling
            // after completion writes a new row only if the previous
            // is marked inactive — the controller handles this.
            e.HasIndex(x => new { x.UserId, x.TrackId });
        });

        b.Entity<SteepleLessonProgress>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.LessonId }).IsUnique();
            e.HasIndex(x => new { x.UserId, x.TrackId });
        });

        b.Entity<MindWordList>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.Category);
            e.HasIndex(x => x.IsPublished);
        });

        b.Entity<MindBrainTeaser>(e =>
        {
            e.HasIndex(x => x.Category);
            e.HasIndex(x => x.IsPublished);
        });

        b.Entity<MindCompletion>(e =>
        {
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.UserId, x.GameType });
            e.HasIndex(x => new { x.UserId, x.CompletedAt });
        });

        b.Entity<CrosswordPuzzle>(e =>
        {
            e.HasIndex(x => x.IsPublished);
            e.HasIndex(x => x.Category);
            e.HasIndex(x => x.CreatedByUserId);
            e.HasMany(x => x.Entries)
             .WithOne(x => x.Puzzle!)
             .HasForeignKey(x => x.PuzzleId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CrosswordEntry>(e =>
        {
            e.HasIndex(x => x.PuzzleId);
            e.HasIndex(x => new { x.PuzzleId, x.Number, x.Direction }).IsUnique();
        });

        b.Entity<CrosswordCompletion>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.PuzzleId }).IsUnique();
            e.HasIndex(x => x.UserId);
        });

        b.Entity<CrosswordDraft>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.PuzzleId }).IsUnique();
            // Stored as nvarchar(max) — typical crossword draft is a few
            // hundred bytes once serialised, but the grid size cap of 25x25
            // means worst case is bounded.
            e.Property(x => x.CellsJson).HasColumnType("nvarchar(max)");
            e.Property(x => x.RevealedCellsJson).HasColumnType("nvarchar(max)");
        });

        b.Entity<ProgressPhoto>(e =>
        {
            e.HasKey(x => x.ProgressPhotoId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ObjectKey).HasMaxLength(500).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(100);
            e.Property(x => x.Pose).HasMaxLength(20);
            e.Property(x => x.BodyweightLbs).HasPrecision(6, 2);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => new { x.UserId, x.CapturedAt }).IsDescending(false, true);
            e.HasIndex(x => x.ObjectKey).IsUnique();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        b.Entity<DiaryEntry>(e =>
        {
            e.HasKey(x => x.DiaryEntryId);
            e.Property(x => x.BodyweightLbs).HasPrecision(6, 2);
            e.Property(x => x.BodyFatPct).HasPrecision(5, 2);
            e.Property(x => x.ProgressPhotoIdsJson).HasColumnType("nvarchar(max)");
            e.HasIndex(x => new { x.UserId, x.EntryDate }).IsDescending(false, true);
            e.HasIndex(x => x.SharedToGroupId);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }
}
