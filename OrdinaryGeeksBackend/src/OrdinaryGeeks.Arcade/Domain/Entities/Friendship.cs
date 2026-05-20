using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// Undirected friendship. Always store with PlayerAId &lt; PlayerBId (CHECK constraint enforces).
/// One row per pair regardless of who initiated; InitiatorId records that.
///
/// Always hard-deleted: the composite PK (PlayerAId, PlayerBId) means a
/// soft-deleted row would block reuse of the same pair.
/// </summary>
public class Friendship : ISoftDeletable, ITimestamped, IConcurrent, IAlwaysHardDelete
{
    public Guid PlayerAId { get; set; }
    public PlayerProfile? PlayerA { get; set; }
    public Guid PlayerBId { get; set; }
    public PlayerProfile? PlayerB { get; set; }

    /// <summary>'pending' | 'accepted' | 'blocked'.</summary>
    public required string Status { get; set; }
    public Guid InitiatorId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    /// <summary>
    /// Helper: returns (lower, higher) tuple of two GUIDs to satisfy the storage invariant.
    /// </summary>
    public static (Guid A, Guid B) Canonicalize(Guid x, Guid y)
        => x.CompareTo(y) < 0 ? (x, y) : (y, x);
}
