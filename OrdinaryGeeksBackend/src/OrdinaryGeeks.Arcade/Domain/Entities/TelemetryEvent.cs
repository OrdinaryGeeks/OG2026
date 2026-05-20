namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// Raw client-submitted analytics row. The Kind field is the small set of
/// event-shapes the client emits (e.g. "session_start", "level_complete",
/// "purchase"); the Payload column is the variable, kind-specific body
/// stored as JSON so we don't have to migrate every time a client adds a
/// field. Rate-limiting (per player, per kind) is enforced in the
/// telemetry endpoint, not at the database.
/// </summary>
public class TelemetryEvent
{
    public long Id { get; set; }
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }

    /// <summary>Short, lower-snake-case event name. ≤64 chars enforced by config.</summary>
    public required string Kind { get; set; }

    /// <summary>JSON-serialised payload — shape varies by Kind.</summary>
    public required string PayloadJson { get; set; }

    public DateTime ReceivedAt { get; set; }
}
