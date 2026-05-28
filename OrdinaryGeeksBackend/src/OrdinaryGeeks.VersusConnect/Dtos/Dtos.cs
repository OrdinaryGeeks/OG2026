using OrdinaryGeeks.VersusConnect.Domain;

namespace OrdinaryGeeks.VersusConnect.Dtos;

public record PlayerProfileDto(
    string UserId,
    string DisplayName,
    string? Bio,
    string? AvatarUrl,
    decimal? HomeLatitude,
    decimal? HomeLongitude,
    double AvgReliability,
    double AvgFun,
    int RatingCount,
    int EventsHosted,
    int EventsAttended
);

public record UpdateProfileRequest(
    string DisplayName,
    string? Bio,
    decimal? HomeLatitude,
    decimal? HomeLongitude
);

public record SetAvatarRequest(string ObjectKey);

public record EventSummaryDto(
    long EventId,
    string Title,
    GameType GameType,
    string? GameLabel,
    EventMode Mode,
    DateTime StartsAt,
    DateTime? EndsAt,
    decimal Latitude,
    decimal Longitude,
    string? VenueName,
    string? Address,
    double DistanceKm,
    int? MaxPlayers,
    int GoingCount,
    int WaitlistCount,
    EventStatus Status,
    string HostUserId,
    string HostDisplayName,
    string? HostAvatarUrl
);

public record EventDetailDto(
    EventSummaryDto Summary,
    string? Description,
    IReadOnlyList<SignupDto> Signups,
    SignupStatus? MySignupStatus,
    bool ICanRate,
    double? MyEventRating
);

public record SignupDto(
    long EventSignupId,
    string UserId,
    string DisplayName,
    string? AvatarUrl,
    SignupStatus Status,
    string? Note,
    DateTime JoinedAt
);

public record CreateEventRequest(
    string Title,
    string? Description,
    GameType GameType,
    string? GameLabel,
    EventMode Mode,
    string? VenueName,
    string? Address,
    decimal Latitude,
    decimal Longitude,
    DateTime StartsAt,
    DateTime? EndsAt,
    int? MaxPlayers,
    int? MaxSignups
);

public record UpdateSignupRequest(SignupStatus Status, string? Note);

public record RateEventRequest(byte Stars, string? Comment);

public record RatePlayerRequest(string RatedUserId, byte Reliability, byte Fun, string? Comment);

public record FriendDto(
    long FriendshipId,
    string UserId,
    string DisplayName,
    string? AvatarUrl,
    FriendshipStatus Status,
    bool TheyRequested,
    DateTime CreatedAt,
    DateTime? RespondedAt
);

public record FriendRequestRequest(string AddresseeUserId);

public record RegisterDeviceRequest(
    DevicePlatform Platform,
    string PushToken,
    string? DeviceLabel,
    string? AppVersion
);
