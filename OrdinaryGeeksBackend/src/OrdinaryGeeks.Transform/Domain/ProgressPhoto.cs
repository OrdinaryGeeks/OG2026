namespace OrdinaryGeeks.Transform.Domain;

/// <summary>
/// A workout/transformation progress photo. Private to the user — viewers get
/// short-lived signed URLs, never direct R2 URLs.
/// </summary>
public class ProgressPhoto
{
    public long ProgressPhotoId { get; set; }
    public string UserId { get; set; } = null!;
    public string ObjectKey { get; set; } = null!;

    public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }

    /// <summary>"front", "side", "back" — pose label for comparison views.</summary>
    public string? Pose { get; set; }

    /// <summary>Optional snapshot of bodyweight at time of photo (lbs).</summary>
    public decimal? BodyweightLbs { get; set; }

    public string? Notes { get; set; }

    /// <summary>When the photo was *taken* (client-supplied). CreatedAt is server insert time.</summary>
    public DateTime? CapturedAt { get; set; }

    public bool UploadConfirmed { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
