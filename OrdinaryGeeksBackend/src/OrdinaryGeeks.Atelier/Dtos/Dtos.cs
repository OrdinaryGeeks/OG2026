namespace OrdinaryGeeks.Atelier.Dtos;

// ─── Vendor ────────────────────────────────────────────────────
public record VendorDto(
    Guid Id,
    string Name,
    string Handle,
    string Craft,
    string Location,
    string Bio,
    string IconKey,
    string PaletteBg,
    string PaletteAccent,
    decimal Rating,
    int ReviewCount,
    bool RequiresApproval,
    string TimeZoneId,
    int BufferMinutes,
    int Waitlist,
    List<ServiceDto> Services
);

public record ServiceDto(
    Guid Id,
    string Name,
    int DurationMinutes,
    int PriceCents,
    int SortOrder,
    bool IsActive,
    int? SlotMinutesOverride
);

// ─── Subscription ──────────────────────────────────────────────
public record SubscriptionDto(
    Guid Id,
    string ClientId,
    Guid VendorId,
    string ClientName,
    string Status,
    DateTime CreatedAt,
    DateTime? DecidedAt
);

public record CreateSubscriptionRequest(Guid VendorId);

public record DecideSubscriptionRequest(string Decision); // "approve" | "decline"

// ─── Booking ───────────────────────────────────────────────────
public record BookingDto(
    Guid Id,
    string ClientId,
    Guid VendorId,
    Guid ServiceId,
    string ClientName,
    string VendorName,
    string ServiceName,
    DateTime StartsAt,
    DateTime EndsAt,
    string Status,
    string? ClientNote,
    string? VendorNote,
    DateTime CreatedAt,
    DateTime? DecidedAt
);

public record CreateBookingRequest(
    Guid VendorId,
    Guid ServiceId,
    DateTime StartsAt,
    string? ClientNote
);

public record DecideBookingRequest(
    string Decision,             // "confirm" | "decline"
    string? VendorNote,
    DateTime? SuggestedStartsAt  // optional counter-offer
);

// ─── Auth-ish ──────────────────────────────────────────────────
// Pretend identity. Send X-User-Id header for now.
public record UserDto(string Id, string Email, string DisplayName, string Role);

// ─── Auth ──────────────────────────────────────────────────────
public record RegisterRequest(string Email, string DisplayName, string Password, string? Role);
public record LoginRequest(string Email, string Password);
public record RefreshRequest(string RefreshToken);
public record LogoutRequest(string RefreshToken);

public record AuthResponse(
    UserDto User,
    string AccessToken,
    DateTime AccessExpiresAt,
    string RefreshToken,
    DateTime RefreshExpiresAt
);

// ─── Devices (FCM) ─────────────────────────────────────────────
public record RegisterDeviceRequest(string FcmToken, string Platform);

// ─── Availability ──────────────────────────────────────────────
public record AvailabilityDayDto(DateOnly Date, List<DateTime> Slots);

public record ScheduleRuleDto(
    Guid Id,
    int DayOfWeek,
    int StartMinute,
    int EndMinute,
    int SlotMinutes
);
public record UpsertScheduleRuleRequest(
    int DayOfWeek,
    int StartMinute,
    int EndMinute,
    int SlotMinutes
);

public record TimeOffDto(
    Guid Id,
    DateTime StartsAt,
    DateTime EndsAt,
    string? Reason
);
public record CreateTimeOffRequest(DateTime StartsAt, DateTime EndsAt, string? Reason);

// ─── Reviews ───────────────────────────────────────────────────
public record ReviewDto(
    Guid Id,
    Guid BookingId,
    Guid VendorId,
    string ClientId,
    string ClientName,
    int Rating,
    string? Body,
    DateTime CreatedAt,
    DateTime? EditedAt
);

public record CreateReviewRequest(Guid BookingId, int Rating, string? Body);
public record UpdateReviewRequest(int Rating, string? Body);

public record VendorRatingSummary(decimal Average, int Count);

// ─── Calendar subscription secret ──────────────────────────────
/// <summary>
/// Issued exactly once per mint/rotate. <c>Secret</c> is the cleartext token
/// the caller pastes into Apple/Google/Outlook Calendar; the server stores
/// only its hash, so this response is the only opportunity the user has to
/// capture the value. <c>ClientFeedUrl</c> is the convenience URL that
/// composes the secret into the right path.
/// </summary>
public record CalendarSecretIssued(
    string Secret,
    string ClientFeedUrl,
    DateTime CreatedAt
);
