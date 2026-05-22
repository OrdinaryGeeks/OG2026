namespace OrdinaryGeeks.Wardrobe.Domain;

/// <summary>
/// A photo of a garment a user has uploaded to their wardrobe.
/// Private: the underlying R2 object is NOT publicly readable — viewers get a
/// short-lived signed URL on each list/get response.
/// </summary>
public class GarmentPhoto
{
    public long GarmentPhotoId { get; set; }
    public string UserId { get; set; } = null!;

    /// <summary>R2 object key — the source of truth. Public URLs are built from this.</summary>
    public string ObjectKey { get; set; } = null!;

    public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }

    public string? Caption { get; set; }
    public string? Category { get; set; }   // e.g. "top", "shoes" — freeform for now
    public string? ColorHex { get; set; }   // e.g. "#1f2937"

    /// <summary>Set true after the client confirms the upload finished. Pending
    /// rows are pruned by a future job; for now they're just hidden from list.</summary>
    public bool UploadConfirmed { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
