namespace OrdinaryGeeks.GrillCook.Models;

// ── Knowledge ────────────────────────────────────────────────────────────────

public record KnowledgeEntryDto(
    Guid    Id,
    string  Food,
    string? Cut,
    string  Method,           // wire form: "grill", "oven", ...
    int?    TempF,
    int?    TimeMinutes,
    string? TimeUnit,
    int?    InternalTargetF,
    string? Notes,
    string  Source,           // "system" | "user"
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record CreateKnowledgeRequest(
    string  Food,
    string? Cut,
    string  Method,
    int?    TempF,
    int?    TimeMinutes,
    string? TimeUnit,
    int?    InternalTargetF,
    string? Notes
);

public record UpdateKnowledgeRequest(
    string  Food,
    string? Cut,
    string  Method,
    int?    TempF,
    int?    TimeMinutes,
    string? TimeUnit,
    int?    InternalTargetF,
    string? Notes
);

// ── Cook sessions ────────────────────────────────────────────────────────────

public record CookSessionDto(
    Guid    Id,
    Guid?   KnowledgeEntryId,
    string  Food,
    string? Cut,
    string  Method,
    int?    TargetTimeMinutes,
    int?    TargetTempF,
    int?    TargetInternalF,
    int?    ActualTimeMinutes,
    int?    ActualTempF,
    int?    ActualInternalF,
    string? Notes,
    DateTime StartedAt,
    DateTime? EndedAt
);

public record StartCookSessionRequest(
    Guid?   KnowledgeEntryId,
    string  Food,
    string? Cut,
    string  Method,
    int?    TargetTimeMinutes,
    int?    TargetTempF,
    int?    TargetInternalF,
    string? Notes,
    DateTime? StartedAtUtc          // optional override — defaults to server-now
);

public record UpdateCookSessionRequest(
    string? Food,
    string? Cut,
    string? Method,
    int?    TargetTimeMinutes,
    int?    TargetTempF,
    int?    TargetInternalF,
    int?    ActualTimeMinutes,
    int?    ActualTempF,
    int?    ActualInternalF,
    string? Notes
);

public record EndCookSessionRequest(
    int?    ActualTimeMinutes,
    int?    ActualTempF,
    int?    ActualInternalF,
    string? Notes,
    DateTime? EndedAtUtc            // optional override — defaults to server-now
);
