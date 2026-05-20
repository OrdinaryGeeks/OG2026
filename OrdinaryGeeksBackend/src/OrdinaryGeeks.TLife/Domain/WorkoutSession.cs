using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// One named workout (e.g. "Push Day") on a particular date. Owns a
/// collection of <see cref="ExerciseEntry"/> records.
/// </summary>
public class WorkoutSession
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Local-app id so client can re-sync without dupes.</summary>
    [MaxLength(64)]
    public string? ClientId { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>YYYY-MM-DD as stored by the Flutter client.</summary>
    [Required, MaxLength(10)]
    public string Date { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ICollection<ExerciseEntry> Exercises { get; set; } =
        new List<ExerciseEntry>();
}
