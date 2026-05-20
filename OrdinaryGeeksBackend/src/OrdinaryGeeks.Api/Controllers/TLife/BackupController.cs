using System.Security.Claims;
using OrdinaryGeeks.Shared.Identity;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Whole-account backup and restore. The same payload format is consumed
/// by the React web app, the Flutter mobile app, and any external tool —
/// it's a versioned JSON file containing every user-owned record.
///
/// Endpoints:
///   GET  /api/backup/export                Export my own data
///   POST /api/backup/import                Import into my account
///   GET  /api/backup/admin/{userId}        Admin: export any user's data
///   POST /api/backup/admin/{userId}        Admin: import into any user
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/backup")]
public class BackupController : ControllerBase
{
    private readonly TLifeDbContext _db;
    private readonly UserManager<ApplicationUser> _userMgr;

    public BackupController(TLifeDbContext db,
        UserManager<ApplicationUser> userMgr)
    {
        _db = db;
        _userMgr = userMgr;
    }

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    [HttpGet("export")]
    public Task<IActionResult> Export() => ExportInternal(Uid, asAttachment: true);

    [HttpGet("admin/{userId}")]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public Task<IActionResult> AdminExport(string userId) =>
        ExportInternal(userId, asAttachment: true);

    [HttpPost("import")]
    public async Task<ActionResult<ImportResult>> Import(
        [FromBody] FullBackup backup,
        [FromQuery] bool overwriteExisting = true,
        [FromQuery] bool replaceAll = false)
    {
        var opts = new ImportOptions
        {
            OverwriteExisting = overwriteExisting,
            ReplaceAll = replaceAll,
        };
        var res = await ImportInternal(Uid, backup, opts);
        return Ok(res);
    }

    [HttpPost("admin/{userId}")]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<ActionResult<ImportResult>> AdminImport(
        string userId,
        [FromBody] FullBackup backup,
        [FromQuery] bool overwriteExisting = true,
        [FromQuery] bool replaceAll = false)
    {
        var target = await _userMgr.FindByIdAsync(userId);
        if (target == null) return NotFound(new { error = "User not found." });
        var opts = new ImportOptions
        {
            OverwriteExisting = overwriteExisting,
            ReplaceAll = replaceAll,
        };
        return Ok(await ImportInternal(userId, backup, opts));
    }

    // ── implementation ────────────────────────────────────────────────────

    private async Task<IActionResult> ExportInternal(
        string userId, bool asAttachment)
    {
        var user = await _userMgr.FindByIdAsync(userId);
        if (user == null) return NotFound();

        var foods = await _db.UserFoodItems.AsNoTracking()
            .Where(x => x.UserId == userId).ToListAsync();
        var sessions = await _db.WorkoutSessions.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Include(x => x.Exercises)
            .ToListAsync();
        var exercises = await _db.Exercises.AsNoTracking()
            .Where(x => x.UserId == userId).ToListAsync();
        var meals = await _db.Meals.AsNoTracking()
            .Where(x => x.UserId == userId).ToListAsync();
        var groceryLists = await _db.GroceryLists.AsNoTracking()
            .Include(g => g.Items)
            .Where(x => x.UserId == userId).ToListAsync();
        var activePlan = await _db.UserMealPlans.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive);

        var backup = new FullBackup
        {
            Version = 1,
            ExportedAt = DateTime.UtcNow,
            Source = "server",
            User = new BackupUserInfo
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                DisplayName = user.DisplayName,
            },
            FoodItems = foods.Select(FoodItemDto.FromUser).ToList(),
            WorkoutSessions = sessions.Select(WorkoutSessionDto.From).ToList(),
            Exercises = exercises.Select(ExerciseEntryDto.From).ToList(),
            Meals = meals.Select(MealEntryDto.From).ToList(),
            GroceryLists = groceryLists.Select(GroceryListDto.From).ToList(),
            ActiveMealPlanId = activePlan?.MealPlanId,
            ActiveMealPlanStartDate = activePlan?.StartDate,
            ActiveMealPlanTargetCalories = activePlan?.TargetCalories,
        };

        var json = JsonSerializer.Serialize(backup, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition =
                System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        });
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);

        if (asAttachment)
        {
            var filename =
                $"transformativelife-{user.Email}-{DateTime.UtcNow:yyyyMMdd-HHmm}.json";
            return File(bytes, "application/json", filename);
        }
        return Content(json, "application/json");
    }

    private async Task<ImportResult> ImportInternal(
        string userId, FullBackup backup, ImportOptions opts)
    {
        var result = new ImportResult();
        if (backup.Version > 1)
            result.Warnings.Add(
                $"Backup version {backup.Version} is newer than this server " +
                "supports. Some fields may be ignored.");

        if (opts.ReplaceAll)
        {
            // Wipe the destination user's data first.
            var foodCount = await _db.UserFoodItems
                .Where(x => x.UserId == userId).ExecuteDeleteAsync();
            var sessionCount = await _db.WorkoutSessions
                .Where(x => x.UserId == userId).ExecuteDeleteAsync();
            var exCount = await _db.Exercises
                .Where(x => x.UserId == userId).ExecuteDeleteAsync();
            var mealCount = await _db.Meals
                .Where(x => x.UserId == userId).ExecuteDeleteAsync();
            result.Warnings.Add(
                $"Replaced existing: {foodCount} foods, {sessionCount} sessions, " +
                $"{exCount} exercises, {mealCount} meals.");
        }

        // ── Foods ────────────────────────────────────────────────────────
        foreach (var f in backup.FoodItems)
        {
            UserFoodItem? existing = null;
            if (!string.IsNullOrEmpty(f.ClientId))
                existing = await _db.UserFoodItems.FirstOrDefaultAsync(
                    x => x.UserId == userId && x.ClientId == f.ClientId);

            if (existing == null)
            {
                _db.UserFoodItems.Add(new UserFoodItem
                {
                    UserId = userId,
                    ClientId = f.ClientId,
                    Name = f.Name,
                    Brand = f.Brand,
                    ServingSize = f.ServingSize,
                    ServingUnit = f.ServingUnit,
                    Nutrition = f.Nutrition,
                    CreatedAt = f.CreatedAt == default ? DateTime.UtcNow : f.CreatedAt,
                });
                result.FoodItemsImported++;
            }
            else if (opts.OverwriteExisting)
            {
                existing.Name = f.Name;
                existing.Brand = f.Brand;
                existing.ServingSize = f.ServingSize;
                existing.ServingUnit = f.ServingUnit;
                existing.Nutrition = f.Nutrition;
                existing.UpdatedAt = DateTime.UtcNow;
                result.FoodItemsImported++;
            }
            else
            {
                result.Skipped++;
            }
        }

        // ── Sessions ─────────────────────────────────────────────────────
        // Map old session IDs → new server IDs so we can re-link exercises.
        var sessionIdMap = new Dictionary<Guid, Guid>();
        foreach (var s in backup.WorkoutSessions)
        {
            WorkoutSession? existing = null;
            if (!string.IsNullOrEmpty(s.ClientId))
                existing = await _db.WorkoutSessions.FirstOrDefaultAsync(
                    x => x.UserId == userId && x.ClientId == s.ClientId);

            if (existing == null)
            {
                var row = new WorkoutSession
                {
                    UserId = userId,
                    ClientId = s.ClientId,
                    Name = s.Name,
                    Date = s.Date,
                    CreatedAt = s.CreatedAt == default ? DateTime.UtcNow : s.CreatedAt,
                };
                _db.WorkoutSessions.Add(row);
                await _db.SaveChangesAsync(); // need the new Id immediately
                sessionIdMap[s.Id] = row.Id;
                result.WorkoutSessionsImported++;
            }
            else
            {
                if (opts.OverwriteExisting)
                {
                    existing.Name = s.Name;
                    existing.Date = s.Date;
                    existing.UpdatedAt = DateTime.UtcNow;
                    result.WorkoutSessionsImported++;
                }
                else result.Skipped++;
                sessionIdMap[s.Id] = existing.Id;
            }
        }

        // ── Exercises ────────────────────────────────────────────────────
        // Use exercises from `Exercises` if present; otherwise derive from
        // each session's nested list (older clients embed them).
        var allExercises = backup.Exercises.Count > 0
            ? backup.Exercises
            : backup.WorkoutSessions.SelectMany(s => s.Exercises).ToList();

        foreach (var e in allExercises)
        {
            ExerciseEntry? existing = null;
            if (!string.IsNullOrEmpty(e.ClientId))
                existing = await _db.Exercises.FirstOrDefaultAsync(
                    x => x.UserId == userId && x.ClientId == e.ClientId);

            // Re-map session id if we just inserted a new one.
            Guid? mappedSessionId = e.WorkoutSessionId;
            if (mappedSessionId.HasValue &&
                sessionIdMap.TryGetValue(mappedSessionId.Value, out var newSid))
            {
                mappedSessionId = newSid;
            }

            if (existing == null)
            {
                _db.Exercises.Add(new ExerciseEntry
                {
                    UserId = userId,
                    ClientId = e.ClientId,
                    WorkoutSessionId = mappedSessionId,
                    Date = e.Date,
                    WorkoutType = e.WorkoutType,
                    Name = e.Name,
                    BodyParts = e.BodyParts,
                    Sets = e.Sets,
                    Reps = e.Reps,
                    Weight = e.Weight,
                    SetData = e.SetData,
                    Duration = e.Duration,
                    Distance = e.Distance,
                    CaloriesBurned = e.CaloriesBurned,
                    Notes = e.Notes,
                    PhotoPaths = e.PhotoPaths,
                    IsOutdoorRun = e.IsOutdoorRun,
                    GpsRoute = e.GpsRoute,
                    FormRating = e.FormRating,
                    DifficultyRating = e.DifficultyRating,
                    SpeedRating = e.SpeedRating,
                    AvgHeartRate = e.AvgHeartRate,
                    MaxHeartRate = e.MaxHeartRate,
                    FromHealthSync = e.FromHealthSync,
                    CreatedAt = e.CreatedAt == default ? DateTime.UtcNow : e.CreatedAt,
                });
                result.ExercisesImported++;
            }
            else if (opts.OverwriteExisting)
            {
                existing.WorkoutSessionId = mappedSessionId;
                existing.Date = e.Date;
                existing.WorkoutType = e.WorkoutType;
                existing.Name = e.Name;
                existing.BodyParts = e.BodyParts;
                existing.Sets = e.Sets;
                existing.Reps = e.Reps;
                existing.Weight = e.Weight;
                existing.SetData = e.SetData;
                existing.Duration = e.Duration;
                existing.Distance = e.Distance;
                existing.CaloriesBurned = e.CaloriesBurned;
                existing.Notes = e.Notes;
                existing.PhotoPaths = e.PhotoPaths;
                existing.IsOutdoorRun = e.IsOutdoorRun;
                existing.GpsRoute = e.GpsRoute;
                existing.FormRating = e.FormRating;
                existing.DifficultyRating = e.DifficultyRating;
                existing.SpeedRating = e.SpeedRating;
                existing.AvgHeartRate = e.AvgHeartRate;
                existing.MaxHeartRate = e.MaxHeartRate;
                existing.FromHealthSync = e.FromHealthSync;
                existing.UpdatedAt = DateTime.UtcNow;
                result.ExercisesImported++;
            }
            else result.Skipped++;
        }

        // ── Meals ────────────────────────────────────────────────────────
        foreach (var m in backup.Meals)
        {
            MealEntry? existing = null;
            if (!string.IsNullOrEmpty(m.ClientId))
                existing = await _db.Meals.FirstOrDefaultAsync(
                    x => x.UserId == userId && x.ClientId == m.ClientId);

            if (existing == null)
            {
                _db.Meals.Add(new MealEntry
                {
                    UserId = userId,
                    ClientId = m.ClientId,
                    Date = m.Date,
                    Category = m.Category,
                    Type = m.Type,
                    Name = m.Name,
                    Size = m.Size,
                    SizeUnit = m.SizeUnit,
                    Calories = m.Calories,
                    Notes = m.Notes,
                    TimeEaten = m.TimeEaten,
                    FoodItemId = m.FoodItemId,
                    ServingsConsumed = m.ServingsConsumed,
                    Nutrition = m.Nutrition,
                    CreatedAt = m.CreatedAt == default ? DateTime.UtcNow : m.CreatedAt,
                });
                result.MealsImported++;
            }
            else if (opts.OverwriteExisting)
            {
                existing.Date = m.Date;
                existing.Category = m.Category;
                existing.Type = m.Type;
                existing.Name = m.Name;
                existing.Size = m.Size;
                existing.SizeUnit = m.SizeUnit;
                existing.Calories = m.Calories;
                existing.Notes = m.Notes;
                existing.TimeEaten = m.TimeEaten;
                existing.FoodItemId = m.FoodItemId;
                existing.ServingsConsumed = m.ServingsConsumed;
                existing.Nutrition = m.Nutrition;
                existing.UpdatedAt = DateTime.UtcNow;
                result.MealsImported++;
            }
            else result.Skipped++;
        }

        await _db.SaveChangesAsync();
        return result;
    }
}
