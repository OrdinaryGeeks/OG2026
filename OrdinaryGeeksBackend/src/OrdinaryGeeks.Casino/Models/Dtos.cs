namespace OrdinaryGeeks.Casino.Models;

// ── Sessions ──────────────────────────────────────────────────────────────────

/// <summary>Start a new session. <paramref name="StartedAt"/> defaults to now if omitted.</summary>
public record StartSessionRequest(
    string CasinoName,
    decimal BuyIn,
    string? PrimaryGame,
    DateTime? StartedAt,
    string? Notes);

/// <summary>Close (cash out) a session. <paramref name="EndedAt"/> defaults to now if omitted.</summary>
public record CloseSessionRequest(
    decimal CashOut,
    DateTime? EndedAt);

/// <summary>List-row view of a session, including derived net + duration.</summary>
public record SessionSummary(
    Guid Id,
    string CasinoName,
    string? PrimaryGame,
    decimal BuyIn,
    decimal? CashOut,
    decimal Net,
    int PointsEarned,
    DateTime StartedAt,
    DateTime? EndedAt,
    int DurationMinutes,
    string Status,
    int EventCount);

/// <summary>Full session detail: the summary plus its event timeline.</summary>
public record SessionDetail(
    SessionSummary Session,
    IReadOnlyList<EventDto> Events);

// ── Events ────────────────────────────────────────────────────────────────────

/// <summary>Add one at-the-table outcome (Table Mode tap). Positive Amount = win.</summary>
public record AddEventRequest(
    string Game,
    decimal Amount,
    int Points,
    string? Note,
    DateTime? At);

public record EventDto(
    Guid Id,
    Guid SessionId,
    string Game,
    decimal Amount,
    int Points,
    string? Note,
    DateTime At);

// ── Stats ─────────────────────────────────────────────────────────────────────

public record GameBreakdown(string Game, decimal Net, int Count, int Points);

public record CasinoBreakdown(string CasinoName, decimal Net, int Sessions);

/// <summary>Aggregate view over a date window. Net = total cash-out minus total buy-in
/// for closed sessions, plus signed event totals for sessions still open.</summary>
public record StatsResponse(
    int SessionCount,
    int OpenSessionCount,
    decimal TotalBuyIn,
    decimal TotalCashOut,
    decimal NetResult,
    int TotalPoints,
    int TotalTimeMinutes,
    IReadOnlyList<GameBreakdown> ByGame,
    IReadOnlyList<CasinoBreakdown> ByCasino);
