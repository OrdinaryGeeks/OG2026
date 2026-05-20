using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// A user's enrollment in a track. The "current day" the user is on
/// derives from <see cref="StartedAt"/> plus elapsed days; we cap
/// progress to DurationDays and let the user advance no faster than
/// one lesson per day. Completed lessons are tracked separately in
/// <see cref="SteepleLessonProgress"/>.
/// </summary>
public class SteepleEnrollment
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public Guid TrackId { get; set; }
    public SteepleTrack? Track { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Inactive enrollments are kept for history (so the user can re-enroll
    /// later) but hidden from the active list.
    /// </summary>
    public bool IsActive { get; set; } = true;
}
