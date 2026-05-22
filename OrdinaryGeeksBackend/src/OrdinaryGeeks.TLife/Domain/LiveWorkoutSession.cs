using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// An in-progress workout being streamed from a wearable (Galaxy Watch).
/// Represents the whole workout (not a single exercise) — exercises performed
/// during the workout are recorded as <see cref="LiveExerciseSegment"/> rows
/// so each one's calorie burn can be attributed to the right
/// <see cref="ExerciseEntry"/> when the user logs it on the phone.
/// </summary>
public class LiveWorkoutSession
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Workout name supplied by the phone when the user taps Start
    /// (e.g. "Push day", "Morning Run"). Free text, not an exercise type.
    /// </summary>
    [Required, MaxLength(80)]
    public string ExerciseName { get; set; } = "Workout";

    /// <summary>"cardio" or "strength" — picked on the phone at start.</summary>
    [Required, MaxLength(20)]
    public string WorkoutType { get; set; } = "strength";

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime? EndedAt { get; set; }

    /// <summary>Most recent cumulative-calorie sample reported by the watch.</summary>
    public int LastCalories { get; set; }

    /// <summary>Most recent heart-rate sample (bpm) reported by the watch.</summary>
    public int? LastHeartRate { get; set; }

    /// <summary>Peak heart rate observed during the session.</summary>
    public int? MaxHeartRate { get; set; }

    /// <summary>
    /// Sum of every HR sample posted by the watch. Stored alongside
    /// <see cref="HrSampleCount"/> so the average can be recomputed cheaply
    /// without a time-series table.
    /// </summary>
    public long HrSampleSum { get; set; }

    public int HrSampleCount { get; set; }

    /// <summary>Convenience read of HrSampleSum / HrSampleCount.</summary>
    public int? AvgHeartRate => HrSampleCount == 0
        ? null
        : (int)(HrSampleSum / HrSampleCount);

    /// <summary>Cumulative distance in meters (cardio sessions only).</summary>
    public double? DistanceMeters { get; set; }

    public DateTime? LastSampleAt { get; set; }

    public ICollection<LiveExerciseSegment> Segments { get; set; }
        = new List<LiveExerciseSegment>();
}
