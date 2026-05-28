namespace OrdinaryGeeks.TLife.Dtos;

public record DiaryEntryResponse(
    long DiaryEntryId,
    string UserId,
    string? AuthorDisplayName,
    DateTime EntryDate,
    string? Title,
    string? Body,
    decimal? BodyweightLbs,
    decimal? BodyFatPct,
    int? CaloriesIn,
    int? CaloriesOut,
    int? WorkoutsCompleted,
    IReadOnlyList<ProgressPhotoResponse> Photos,
    Guid? SharedToGroupId,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record CreateDiaryEntryRequest(
    DateTime EntryDate,
    string? Title,
    string? Body,
    decimal? BodyweightLbs,
    decimal? BodyFatPct,
    int? CaloriesIn,
    int? CaloriesOut,
    int? WorkoutsCompleted,
    IReadOnlyList<long>? ProgressPhotoIds,
    Guid? SharedToGroupId);

public record UpdateDiaryEntryRequest(
    DateTime? EntryDate,
    string? Title,
    string? Body,
    decimal? BodyweightLbs,
    decimal? BodyFatPct,
    int? CaloriesIn,
    int? CaloriesOut,
    int? WorkoutsCompleted,
    IReadOnlyList<long>? ProgressPhotoIds,
    Guid? SharedToGroupId,
    bool? Unshare);
