using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// A single exercise log line. Belongs to a <see cref="WorkoutSession"/>.
/// Per-set data, GPS routes, and photo paths are stored as JSON strings
/// so the schema doesn't have to track child tables for things the
/// Flutter app handles as JSON locally.
/// </summary>
public class ExerciseEntry
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(64)]
    public string? ClientId { get; set; }

    public Guid? WorkoutSessionId { get; set; }
    public WorkoutSession? WorkoutSession { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    public string Date { get; set; } = string.Empty;

    /// <summary>"cardio" or "weightlifting".</summary>
    [Required, MaxLength(40)]
    public string WorkoutType { get; set; } = "weightlifting";

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Comma-separated body parts list ("Chest,Triceps").</summary>
    [MaxLength(500)]
    public string BodyParts { get; set; } = string.Empty;

    // Legacy single-value fields
    public int? Sets { get; set; }
    public int? Reps { get; set; }
    public double? Weight { get; set; }

    /// <summary>JSON-encoded array of {setNumber, reps, weight}.</summary>
    public string? SetData { get; set; }

    public double? Duration { get; set; }
    public double? Distance { get; set; }
    public int? CaloriesBurned { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    /// <summary>JSON-encoded array of file paths (local-only on phone).</summary>
    public string? PhotoPaths { get; set; }

    public bool IsOutdoorRun { get; set; }

    /// <summary>JSON-encoded GPS route.</summary>
    public string? GpsRoute { get; set; }

    public int? FormRating { get; set; }
    public int? DifficultyRating { get; set; }
    public int? SpeedRating { get; set; }

    public int? AvgHeartRate { get; set; }
    public int? MaxHeartRate { get; set; }

    public bool FromHealthSync { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
