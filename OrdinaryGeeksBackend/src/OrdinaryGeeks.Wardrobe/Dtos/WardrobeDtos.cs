namespace OrdinaryGeeks.Wardrobe.Dtos;

public record CreateUploadUrlRequest(string ContentType, string? Extension);

public record CreateUploadUrlResponse(
    long GarmentPhotoId,
    string ObjectKey,
    string UploadUrl,
    string UploadMethod,
    DateTimeOffset ExpiresAt);

public record ConfirmUploadRequest(
    long? SizeBytes,
    int? Width,
    int? Height,
    string? Caption,
    string? Category,
    string? ColorHex);

public record GarmentPhotoResponse(
    long GarmentPhotoId,
    string ObjectKey,
    string? Caption,
    string? Category,
    string? ColorHex,
    int? Width,
    int? Height,
    long? SizeBytes,
    string? ContentType,
    DateTime CreatedAt,
    string ViewUrl,
    DateTimeOffset ViewUrlExpiresAt);

public record UpdateGarmentRequest(string? Caption, string? Category, string? ColorHex);
