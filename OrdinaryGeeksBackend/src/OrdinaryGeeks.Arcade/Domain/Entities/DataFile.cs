using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// Unified envelope storage. One row = one envelope. The payload is stored
/// verbatim as JSON; <see cref="Kind"/> drives schema validation at write time.
/// </summary>
public class DataFile : EntityBase
{
    /// <summary>NULL = cross-game (challenges, shared assets).</summary>
    public Guid? GameId { get; set; }
    public Game? Game { get; set; }

    /// <summary>Matches the envelope's "kind" enum.</summary>
    public required string Kind { get; set; }

    /// <summary>The envelope's "id" field (slug or guid). Unique within (GameId, Kind).</summary>
    public required string EnvelopeId { get; set; }

    public string? Name { get; set; }

    /// <summary>Per-record version. Bumped on every write. Used for optimistic concurrency.</summary>
    public int Version { get; set; } = 1;

    public string? TagsJson { get; set; }

    /// <summary>The full envelope as authored, including $schema, kind, id, version, data.</summary>
    public required string PayloadJson { get; set; }

    /// <summary>
    /// Computed in SQL: JSON_VALUE(PayloadJson, '$."$schema"').
    /// EF maps this as a read-only column (no setter exposure needed by callers,
    /// but EF requires a settable property; configuration ignores it on writes).
    /// </summary>
    public string? SchemaVersion { get; set; }
}
