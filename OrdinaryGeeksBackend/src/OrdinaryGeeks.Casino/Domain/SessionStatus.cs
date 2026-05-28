namespace OrdinaryGeeks.Casino.Domain;

/// <summary>Lifecycle of a <see cref="CasinoSession"/>.</summary>
public enum SessionStatus
{
    /// <summary>The user is still at the casino; no cash-out recorded yet.</summary>
    Open = 0,

    /// <summary>The user has cashed out and ended the session.</summary>
    Closed = 1,
}
