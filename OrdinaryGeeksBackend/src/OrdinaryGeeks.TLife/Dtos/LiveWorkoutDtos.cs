using System.ComponentModel.DataAnnotations;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Dtos;

public class LiveExerciseSegmentDto
{
    public Guid Id { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int CaloriesAtStart { get; set; }
    public int? CaloriesAtEnd { get; set; }
    public int? CaloriesBurned { get; set; }
    public int? AvgHeartRate { get; set; }
    public int? MaxHeartRate { get; set; }

    public static LiveExerciseSegmentDto From(LiveExerciseSegment s) => new()
    {
        Id = s.Id,
        ExerciseName = s.ExerciseName,
        StartedAt = s.StartedAt,
        EndedAt = s.EndedAt,
        CaloriesAtStart = s.CaloriesAtStart,
        CaloriesAtEnd = s.CaloriesAtEnd,
        CaloriesBurned = s.CaloriesBurned,
        AvgHeartRate = s.AvgHeartRate,
        MaxHeartRate = s.MaxHeartRate,
    };
}

public class LiveWorkoutSessionDto
{
    public Guid Id { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public string WorkoutType { get; set; } = "strength";
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int LastCalories { get; set; }
    public int? LastHeartRate { get; set; }
    public int? AvgHeartRate { get; set; }
    public int? MaxHeartRate { get; set; }
    public double? DistanceMeters { get; set; }
    public DateTime? LastSampleAt { get; set; }
    public List<LiveExerciseSegmentDto> Segments { get; set; } = new();

    public static LiveWorkoutSessionDto From(LiveWorkoutSession s) => new()
    {
        Id = s.Id,
        ExerciseName = s.ExerciseName,
        WorkoutType = s.WorkoutType,
        StartedAt = s.StartedAt,
        EndedAt = s.EndedAt,
        LastCalories = s.LastCalories,
        LastHeartRate = s.LastHeartRate,
        AvgHeartRate = s.AvgHeartRate,
        MaxHeartRate = s.MaxHeartRate,
        DistanceMeters = s.DistanceMeters,
        LastSampleAt = s.LastSampleAt,
        Segments = s.Segments
            .OrderBy(x => x.StartedAt)
            .Select(LiveExerciseSegmentDto.From)
            .ToList(),
    };
}

public class StartLiveWorkoutRequest
{
    [Required, MaxLength(80)]
    public string ExerciseName { get; set; } = "Workout";

    /// <summary>"cardio" or "strength".</summary>
    [Required, MaxLength(20)]
    public string WorkoutType { get; set; } = "strength";

    public DateTime? StartedAt { get; set; }
}

public class LiveWorkoutSampleRequest
{
    /// <summary>Cumulative calories since session start.</summary>
    [Range(0, 100_000)]
    public int CaloriesSinceStart { get; set; }

    /// <summary>Current heart rate in bpm (null if no sample available).</summary>
    [Range(20, 250)]
    public int? HeartRate { get; set; }

    /// <summary>Cumulative distance in meters (cardio only).</summary>
    [Range(0, 1_000_000)]
    public double? DistanceMeters { get; set; }

    public DateTime SampledAt { get; set; } = DateTime.UtcNow;
}

public class EndLiveWorkoutRequest
{
    [Range(0, 100_000)]
    public int CaloriesSinceStart { get; set; }

    public DateTime EndedAt { get; set; } = DateTime.UtcNow;

    [Range(0, 86_400)]
    public double? DurationSeconds { get; set; }
}

public class StartExerciseSegmentRequest
{
    [Required, MaxLength(200)]
    public string ExerciseName { get; set; } = string.Empty;
}

public class EndExerciseSegmentRequest
{
    /// <summary>
    /// Optional override — if the phone has a fresher LastCalories than the
    /// server (rare), it can pass it. Normally the server snapshots its own
    /// <see cref="LiveWorkoutSession.LastCalories"/> at end time.
    /// </summary>
    [Range(0, 100_000)]
    public int? CaloriesAtEnd { get; set; }
}
