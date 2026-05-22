using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One exercise within a <see cref="LiveWorkoutSession"/> (e.g. the user added
/// "Bench Press" mid-workout). Calories burned during the segment are computed
/// from the cumulative-calorie snapshots taken at start and end of the segment
/// (<see cref="CaloriesAtEnd"/> − <see cref="CaloriesAtStart"/>). Average HR
/// is computed the same way against the session's running HR accumulator
/// (<see cref="LiveWorkoutSession.HrSampleSum"/> / <see cref="LiveWorkoutSession.HrSampleCount"/>);
/// max HR is tracked directly on the segment as samples arrive.
/// </summary>
public class LiveExerciseSegment
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid LiveWorkoutSessionId { get; set; }
    public LiveWorkoutSession? Session { get; set; }

    [Required, MaxLength(200)]
    public string ExerciseName { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }

    public int CaloriesAtStart { get; set; }
    public int? CaloriesAtEnd { get; set; }

    public long HrSumAtStart { get; set; }
    public int HrCountAtStart { get; set; }
    public long? HrSumAtEnd { get; set; }
    public int? HrCountAtEnd { get; set; }

    /// <summary>Peak HR seen while this segment was the active one.</summary>
    public int? MaxHeartRate { get; set; }

    public int? CaloriesBurned => CaloriesAtEnd.HasValue
        ? Math.Max(0, CaloriesAtEnd.Value - CaloriesAtStart)
        : null;

    public int? AvgHeartRate
    {
        get
        {
            if (!HrSumAtEnd.HasValue || !HrCountAtEnd.HasValue) return null;
            var countDelta = HrCountAtEnd.Value - HrCountAtStart;
            if (countDelta <= 0) return null;
            var sumDelta = HrSumAtEnd.Value - HrSumAtStart;
            return (int)(sumDelta / countDelta);
        }
    }
}
