namespace OrdinaryGeeks.Budget.Models;

// ── Snapshot (whole-state) endpoints ──────────────────────────────────────────

/// <summary>
/// What the client sends when saving its state. The <see cref="Payload"/> is
/// already client-encrypted (AES-GCM, key derived from the user's password
/// via PBKDF2) and base64-encoded.
/// </summary>
public record SaveBudgetRequest(
    string Payload,
    int SchemaVersion,
    int? ExpectedRevision);

public record SaveBudgetResponse(int Revision, DateTime UpdatedAt);

public record LoadBudgetResponse(
    string Payload,
    int SchemaVersion,
    int Revision,
    DateTime UpdatedAt);

// ── Mobile capture queue ──────────────────────────────────────────────────────

/// <summary>
/// One entry from the mobile app's offline capture queue. Each entry is a
/// whole encrypted snapshot captured at some moment in time on the phone.
/// Drained oldest-first from the phone. Server stores them in <see cref="Domain.BudgetCapture"/>
/// rows and the web client applies the newest unapplied capture on demand
/// (last-write-wins).
/// </summary>
public record SubmitCaptureRequest(
    string Payload,
    int SchemaVersion,
    DateTime CapturedAt,
    string? Source);

public record SubmitCaptureResponse(Guid Id, DateTime ReceivedAt);

/// <summary>Returned by GET /api/budget/captures?onlyUnapplied=true&amp;limit=N — list view for the web client.</summary>
public record CaptureSummary(
    Guid Id,
    DateTime CapturedAt,
    DateTime ReceivedAt,
    string? Source,
    int SchemaVersion,
    bool Applied);

/// <summary>
/// Returned by GET /api/budget/captures/{id}. The web client decrypts the
/// payload locally and (if user accepts) calls POST /api/budget/captures/{id}/apply
/// which promotes it into the snapshot table.
/// </summary>
public record CapturePayloadResponse(
    Guid Id,
    string Payload,
    int SchemaVersion,
    DateTime CapturedAt,
    DateTime ReceivedAt,
    string? Source,
    bool Applied);
