namespace OrdinaryGeeks.Casino.Domain;

/// <summary>
/// A single at-the-table outcome captured during a <see cref="CasinoSession"/> —
/// the unit the phone/web "Table Mode" big buttons emit. A win is a positive
/// <see cref="Amount"/>, a loss is negative. Used to compute the session's
/// running net and the per-game breakdown.
/// </summary>
public class SessionEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SessionId { get; set; }

    /// <summary>Shared platform user id (ApplicationUser.Id). Denormalized onto the
    /// event so per-user stats queries don't need to join through the session.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Game this outcome happened at, e.g. "Roulette", "Blackjack", "Slots".</summary>
    public string Game { get; set; } = string.Empty;

    /// <summary>Signed money delta: positive = win, negative = loss.</summary>
    public decimal Amount { get; set; }

    /// <summary>Loyalty/comp points earned by this outcome.</summary>
    public int Points { get; set; }

    public string? Note { get; set; }

    public DateTime At { get; set; } = DateTime.UtcNow;

    public CasinoSession? Session { get; set; }
}
