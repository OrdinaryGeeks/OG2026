namespace OrdinaryGeeks.Casino.Domain;

/// <summary>
/// One casino visit / sit-down. Tracks how much the user brought
/// (<see cref="BuyIn"/>), how much they left with (<see cref="CashOut"/>),
/// which casino, the primary game, time spent (Started/Ended), and points
/// earned. Individual at-the-table outcomes are recorded as
/// <see cref="SessionEvent"/> rows hung off this session.
/// </summary>
public class CasinoSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Shared platform user id (ApplicationUser.Id).</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Free-text casino name, e.g. "Bellagio". Client offers a suggestion list.</summary>
    public string CasinoName { get; set; } = string.Empty;

    /// <summary>Primary game for the session, e.g. "Roulette". Optional — individual
    /// events carry their own game so a session can span tables.</summary>
    public string? PrimaryGame { get; set; }

    /// <summary>How much the user brought to the table (buy-in).</summary>
    public decimal BuyIn { get; set; }

    /// <summary>Amount cashed out. Null until the session is closed.</summary>
    public decimal? CashOut { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    /// <summary>When the session was closed. Null while <see cref="Status"/> is Open.</summary>
    public DateTime? EndedAt { get; set; }

    /// <summary>Loyalty/comp points earned this session (running total).</summary>
    public int PointsEarned { get; set; }

    public string? Notes { get; set; }

    public SessionStatus Status { get; set; } = SessionStatus.Open;

    public ICollection<SessionEvent> Events { get; set; } = new List<SessionEvent>();
}
