namespace OrdinaryGeeks.Goals.Domain;

/// <summary>
/// A photo attached to a <see cref="GoalUpdate"/>. The R2 object is private —
/// viewers get a short-lived signed URL on each read (Wardrobe pattern).
/// <see cref="UserId"/> is the uploader, kept for the user-data purger.
/// Rows are created pending (<see cref="UploadConfirmed"/> = false) when the
/// presigned URL is minted and flip to confirmed after the client posts back.
/// </summary>
public class GoalUpdatePhoto
{
    public Guid Id { get; set; }
    public Guid UpdateId { get; set; }
    public string UserId { get; set; } = "";

    /// <summary>R2 object key — the source of truth. Signed URLs are built from this.</summary>
    public string ObjectKey { get; set; } = "";

    public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }

    public bool UploadConfirmed { get; set; }
    public DateTime CreatedAt { get; set; }

    public GoalUpdate? Update { get; set; }
}
