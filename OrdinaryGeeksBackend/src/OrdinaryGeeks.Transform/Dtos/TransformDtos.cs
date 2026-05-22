namespace OrdinaryGeeks.Transform.Dtos;

public record CreateUploadUrlRequest(string ContentType, string? Extension);

public record CreateUploadUrlResponse(
    long ProgressPhotoId,
    string ObjectKey,
    string UploadUrl,
    string UploadMethod,
    DateTimeOffset ExpiresAt);

public record ConfirmUploadRequest(
    long? SizeBytes,
    int? Width,
    int? Height,
    string? Pose,
    decimal? BodyweightLbs,
    string? Notes,
    DateTime? CapturedAt);

public record ProgressPhotoResponse(
    long ProgressPhotoId,
    string ObjectKey,
    string? Pose,
    decimal? BodyweightLbs,
    string? Notes,
    int? Width,
    int? Height,
    long? SizeBytes,
    string? ContentType,
    DateTime? CapturedAt,
    DateTime CreatedAt,
    string ViewUrl,
    DateTimeOffset ViewUrlExpiresAt);

public record UpdateProgressPhotoRequest(string? Pose, decimal? BodyweightLbs, string? Notes, DateTime? CapturedAt);
