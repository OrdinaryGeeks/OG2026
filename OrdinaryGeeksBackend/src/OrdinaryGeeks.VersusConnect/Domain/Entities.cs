namespace OrdinaryGeeks.VersusConnect.Domain;

/// <summary>
/// One row per OG user who has opted into VersusConnect. The platform's
/// <c>ApplicationUser</c> stays canonical for identity; this row owns the
/// fields that only matter inside VersusConnect (display name shown on
/// events, R2 avatar key, home location).
/// </summary>
public class PlayerProfile
{
    public string UserId { get; set; } = null!;

    /// Display name shown on events and ratings — defaults to the OG
    /// account's display name on opt-in but the user can change it
    /// without affecting other sections.
    public string DisplayName { get; set; } = null!;

    public string? Bio { get; set; }

    /// R2 object key for the avatar. Resolve to a public/signed URL via
    /// <c>IObjectStorage</c>. Nullable while the user hasn't uploaded one.
    public string? AvatarObjectKey { get; set; }

    public decimal? HomeLatitude { get; set; }
    public decimal? HomeLongitude { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class Event
{
    public long EventId { get; set; }

    public string HostUserId { get; set; } = null!;

    public string Title { get; set; } = null!;
    public string? Description { get; set; }

    public GameType GameType { get; set; }
    /// Free text used when GameType is Other (or to refine a known type,
    /// e.g. "3v3 half-court" for Basketball).
    public string? GameLabel { get; set; }
    public EventMode Mode { get; set; }

    /// Free-text venue name shown above the address ("Lincoln Park Court").
    public string? VenueName { get; set; }
    public string? Address { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }

    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }

    /// Soft cap. Signups beyond this go to <c>SignupStatus.Waitlist</c>.
    public int? MaxPlayers { get; set; }

    /// Hard cap on signups including waitlist. Null = unlimited.
    public int? MaxSignups { get; set; }

    public EventStatus Status { get; set; } = EventStatus.Scheduled;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<EventSignup> Signups { get; set; } = new List<EventSignup>();
}

public class EventSignup
{
    public long EventSignupId { get; set; }
    public long EventId { get; set; }
    public Event Event { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public SignupStatus Status { get; set; } = SignupStatus.Going;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class EventRating
{
    public long EventRatingId { get; set; }
    public long EventId { get; set; }
    public string RaterUserId { get; set; } = null!;
    /// 1..5 — caller-validated.
    public byte Stars { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PlayerRating
{
    public long PlayerRatingId { get; set; }
    public long EventId { get; set; }
    public string RaterUserId { get; set; } = null!;
    public string RatedUserId { get; set; } = null!;
    /// "Showed up when they said they would" — 1..5.
    public byte Reliability { get; set; }
    /// "Was fun to play with/against" — 1..5.
    public byte Fun { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PlayerReputation
{
    public string UserId { get; set; } = null!;
    /// Average reliability across all PlayerRatings received. 0 when no ratings.
    public double AvgReliability { get; set; }
    public double AvgFun { get; set; }
    public int RatingCount { get; set; }
    public int EventsHosted { get; set; }
    public int EventsAttended { get; set; }
    public int NoShowCount { get; set; }
    public DateTime LastUpdatedAt { get; set; }
}

public class Friendship
{
    public long FriendshipId { get; set; }
    public string RequesterUserId { get; set; } = null!;
    public string AddresseeUserId { get; set; } = null!;
    public FriendshipStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
}

public class PushDevice
{
    public long PushDeviceId { get; set; }
    public string UserId { get; set; } = null!;
    public DevicePlatform Platform { get; set; }
    public string PushToken { get; set; } = null!;
    public string? AppVersion { get; set; }
    public string? DeviceLabel { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
}
