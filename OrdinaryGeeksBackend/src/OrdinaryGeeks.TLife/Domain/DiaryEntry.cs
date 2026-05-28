using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// A curated diary entry — a snapshot of the user's stats at a point in time,
/// optionally illustrated with progress photos. Private to the user by default;
/// when SharedToGroupId is set, members of that group can read it.
/// </summary>
public class DiaryEntry
{
    public long DiaryEntryId { get; set; }

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public DateTime EntryDate { get; set; }

    [MaxLength(160)]
    public string? Title { get; set; }

    [MaxLength(4000)]
    public string? Body { get; set; }

    public decimal? BodyweightLbs { get; set; }
    public decimal? BodyFatPct { get; set; }
    public int? CaloriesIn { get; set; }
    public int? CaloriesOut { get; set; }
    public int? WorkoutsCompleted { get; set; }

    /// <summary>JSON array of ProgressPhotoId values chosen to illustrate this entry.</summary>
    public string? ProgressPhotoIdsJson { get; set; }

    /// <summary>When set, members of this accountability group can read this entry.</summary>
    public Guid? SharedToGroupId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
