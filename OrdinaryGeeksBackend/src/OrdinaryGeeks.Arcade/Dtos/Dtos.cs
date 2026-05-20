namespace OrdinaryGeeks.Arcade.Dtos;

public sealed record EnvelopeSummaryDto(
    Guid Id,
    string Kind,
    string EnvelopeId,
    string? Name,
    int Version,
    string[]? Tags,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long Total);

public sealed record ProblemBody(ProblemError Error);
public sealed record ProblemError(string Code, string Message, IReadOnlyList<ProblemDetailEntry>? Details = null);
public sealed record ProblemDetailEntry(string Path, string Message);

public sealed record RegisterRequest(string Email, string Password, string DisplayName);
public sealed record LoginRequest(string Email, string Password);
public sealed record LoginResponse(
    string Token,
    DateTime ExpiresAt,
    Guid PlayerId,
    bool IsAdmin,
    string? RefreshToken = null,
    DateTime? RefreshExpiresAt = null);
public sealed record RefreshRequest(string RefreshToken);
public sealed record MeResponse(Guid PlayerId, string DisplayName, bool IsAdmin, string? AvatarRef);

// --- Friends ----------------------------------------------------------------

public sealed record FriendRequestBody(Guid TargetPlayerId);

public sealed record FriendDto(
    Guid PlayerId,
    string DisplayName,
    /// <summary>'accepted' | 'pending-incoming' | 'pending-outgoing' | 'blocked-by-me' | 'blocked-by-them'.</summary>
    string Status,
    DateTime UpdatedAt);

// --- Guilds -----------------------------------------------------------------

public sealed record GuildCreateRequest(string Name, string? Tag, string? Description);

public sealed record GuildSummary(
    Guid Id,
    string Name,
    string? Tag,
    int MemberCount,
    DateTime CreatedAt);

public sealed record GuildMemberDto(Guid PlayerId, string DisplayName, string Role, DateTime JoinedAt);

public sealed record GuildDetail(
    Guid Id,
    string Name,
    string? Tag,
    string? Description,
    Guid LeaderId,
    DateTime CreatedAt,
    IReadOnlyList<GuildMemberDto> Members);

// --- Rooms ------------------------------------------------------------------

public sealed record RoomCreateRequest(
    string GameId,        // game slug, not Guid (matches the SDK)
    string Mode,
    int MaxPlayers = 4,
    bool IsRanked = false);

public sealed record RoomConnection(
    Guid Id,
    string WsUrl,         // e.g. ws://gs.example.com/ws/room/{guid}?access_token=...
    string HubToken,      // also delivered embedded in WsUrl; here for clients that prefer header auth
    DateTime TokenExpiresAt);

public sealed record RoomSummary(
    Guid Id,
    string GameId,        // slug
    string Mode,
    int PlayersCount,
    int MaxPlayers,
    bool IsRanked,
    DateTime CreatedAt);

// ---------------------------------------------------------------------------
// Admin DTOs
// ---------------------------------------------------------------------------

/// <summary>One row from the admin's player-list endpoint.</summary>
public sealed record AdminPlayerSummary(
    Guid Id,
    string DisplayName,
    string? Email,
    bool IsAdmin,
    DateTime CreatedAt);

/// <summary>Response for promote/demote endpoints.</summary>
public sealed record AdminPromotionResult(
    Guid PlayerId,
    string DisplayName,
    bool IsAdmin);

/// <summary>One row from /admin/audit. Display names are snapshotted at
/// action time so deleted/renamed players still show up readable.</summary>
public sealed record AdminAuditEntry(
    Guid Id,
    Guid ActorId,
    string ActorDisplayName,
    Guid TargetId,
    string TargetDisplayName,
    string Action,
    DateTime At,
    string? Reason);

/// <summary>
/// Paged list response. <c>Total</c> is the total row count matching the
/// filter (NOT the page size); divide by page size to compute page count.
/// Used by admin list endpoints so the UI can render "page X of Y" instead
/// of guessing from "did we get a full page back?"
/// </summary>
public sealed record AdminPagedList<T>(
    IReadOnlyList<T> Items,
    int Total);
