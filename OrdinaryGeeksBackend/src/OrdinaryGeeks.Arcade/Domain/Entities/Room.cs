using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class Room : EntityBase
{
    public Guid GameId { get; set; }
    public Game? Game { get; set; }

    public required string Mode { get; set; }   // 'multiplayer-coop' | 'multiplayer-vs'

    public Guid? HostPlayerId { get; set; }
    public PlayerProfile? HostPlayer { get; set; }

    public int MaxPlayers { get; set; } = 4;
    public bool IsRanked { get; set; }

    /// <summary>'open' | 'in_progress' | 'closed'.</summary>
    public string State { get; set; } = "open";

    /// <summary>WS endpoint that the GameServer is listening on for this room.</summary>
    public string? ServerEndpoint { get; set; }

    /// <summary>Periodic + on-shutdown world snapshot from the room actor.</summary>
    public string? WorldStateJson { get; set; }

    public DateTime? ClosedAt { get; set; }

    /// <summary>
    /// Set by <c>EloWritebackWorker</c> once it has consumed this room's
    /// <c>MatchResult</c> rows and applied Elo deltas to the leaderboard.
    /// Null on every open or in-progress room; null on closed unranked
    /// rooms too (the worker only touches ranked games).
    /// </summary>
    public DateTime? EloProcessedAt { get; set; }
}
