using OrdinaryGeeks.Goals.Domain;

namespace OrdinaryGeeks.Goals.Dtos;

public sealed record GoalDto(
    Guid Id,
    string OwnerId,
    string Title,
    string Description,
    string Category,
    string Status,
    bool IsGroup,
    string Visibility,
    string? InviteCode,
    DateTime? TargetDate,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    int ParticipantCount,
    string? CallerRole);

public sealed record CreateGoalRequest(
    string Title,
    string? Description,
    string? Category,
    bool IsGroup,
    string? Visibility,
    DateTime? TargetDate);

public sealed record UpdateGoalRequest(
    string Title,
    string? Description,
    string? Category,
    string? Visibility,
    DateTime? TargetDate);

public sealed record JoinGoalRequest(string InviteCode);
public sealed record InviteFriendRequest(string UserId);

public sealed record ParticipantDto(
    Guid Id, Guid GoalId, string UserId, string? DisplayName, string Role, DateTime JoinedAt);

public sealed record PhotoDto(
    Guid Id,
    Guid UpdateId,
    string ObjectKey,
    string? ContentType,
    int? Width,
    int? Height,
    long? SizeBytes,
    DateTime CreatedAt,
    string Url,
    DateTimeOffset UrlExpiresAt);

public sealed record GoalUpdateDto(
    Guid Id,
    Guid GoalId,
    string? GoalTitle,
    string AuthorId,
    string? AuthorDisplayName,
    string Body,
    DateTime CreatedAt,
    IReadOnlyList<PhotoDto> Photos,
    int CommentCount);

public sealed record CreateUpdateRequest(string Body);

public sealed record CreateUploadUrlRequest(string ContentType, string? Extension);
public sealed record CreateUploadUrlResponse(
    Guid PhotoId, string ObjectKey, string UploadUrl, string UploadMethod, DateTimeOffset ExpiresAt);
public sealed record ConfirmUploadRequest(long? SizeBytes, int? Width, int? Height);

public sealed record CommentDto(
    Guid Id, Guid UpdateId, string AuthorId, string? AuthorDisplayName, string Body, DateTime CreatedAt);
public sealed record CreateCommentRequest(string Body);

public sealed record FriendDto(string UserId, string? DisplayName, string? Email, DateTime FriendsSince);
public sealed record FriendRequestDto(
    Guid Id, string Direction, string UserId, string? DisplayName, string? Email, DateTime CreatedAt);
public sealed record UserSearchResultDto(
    string UserId, string? DisplayName, string? Email, string RelationshipStatus);
public sealed record SendFriendRequest(string AddresseeId);

public static class DtoMapping
{
    public static GoalDto ToDto(this Goal g, int participantCount, string? callerRole)
        => new(g.Id, g.OwnerId, g.Title, g.Description, g.Category, g.Status, g.IsGroup,
            g.Visibility,
            // Only surface the invite code to members of a group goal.
            callerRole != null ? g.InviteCode : null,
            g.TargetDate, g.CreatedAt, g.CompletedAt, participantCount, callerRole);

    public static CommentDto ToDto(this GoalComment c, string? displayName)
        => new(c.Id, c.UpdateId, c.AuthorId, displayName, c.Body, c.CreatedAt);
}
