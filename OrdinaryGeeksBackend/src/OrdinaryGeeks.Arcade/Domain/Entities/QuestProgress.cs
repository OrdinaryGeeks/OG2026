using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// Per-player, per-quest progress. One row per (PlayerId, GameId, QuestId)
/// tuple, optionally room-scoped for co-op campaigns.
///
/// <para>
/// Modelled after <see cref="ChallengeProgress"/>: step state is encoded as
/// JSON inside <see cref="StepProgressJson"/> because the schema of each step
/// is discriminated (eventCount, eventOnce, stat, custom) and the relational
/// schema doesn't need to query into step internals. Reads happen by
/// (PlayerId, GameId, QuestId); writes happen on every relevant event the
/// evaluator processes.
/// </para>
///
/// <para>
/// QuestId is the envelope id (logical slug), NOT a foreign-key GUID — quest
/// definitions live in JSON data files, not the relational catalog. The
/// referential integrity is enforced at the application layer (the evaluator
/// looks up the quest envelope before advancing state).
/// </para>
/// </summary>
public class QuestProgress : IConcurrent
{
    public Guid Id { get; set; }

    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }

    public Guid GameId { get; set; }
    public Game? Game { get; set; }

    /// <summary>QuestDefinition envelope id (logical slug).</summary>
    public required string QuestId { get; set; }

    /// <summary>NULL = singleplayer; non-null = MP-coop room scoping.</summary>
    public Guid? RoomId { get; set; }
    public Room? Room { get; set; }

    /// <summary>
    /// JSON-encoded step state. Shape:
    /// <c>{ "stepId": { "type": "eventCount", "count": 3, "completed": false }, ... }</c>
    /// The evaluator deserializes on read, advances, serializes on write.
    /// </summary>
    public required string StepProgressJson { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
