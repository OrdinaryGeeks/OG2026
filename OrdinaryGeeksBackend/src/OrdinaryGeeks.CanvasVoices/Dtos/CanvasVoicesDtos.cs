using OrdinaryGeeks.CanvasVoices.Domain;

namespace OrdinaryGeeks.CanvasVoices.Dtos;

public sealed record GroupDto(
    Guid Id,
    string Name,
    string Description,
    string OwnerId,
    string Visibility,
    string? InviteCode,
    DateTime CreatedAt,
    int MemberCount,
    string? CallerRole);

public sealed record CreateGroupRequest(string Name, string Description, string Visibility);
public sealed record UpdateGroupRequest(string Name, string Description, string Visibility);
public sealed record JoinGroupRequest(string InviteCode);

public sealed record MembershipDto(Guid Id, Guid GroupId, string UserId, string Role, DateTime JoinedAt);

public sealed record LocationDto(
    Guid Id,
    Guid GroupId,
    string Name,
    string Address,
    double Latitude,
    double Longitude,
    string CreatedByUserId,
    string Notes,
    DateTime CreatedAt);
public sealed record CreateLocationRequest(string Name, string Address, double Latitude, double Longitude, string Notes);

public sealed record EventDto(
    Guid Id,
    Guid GroupId,
    Guid LocationId,
    string? LocationName,
    string Title,
    string Description,
    DateTime OccurredAt,
    string Status,
    string ProposedByUserId,
    string? DecidedByUserId,
    DateTime? DecidedAt,
    string? DecisionNote,
    DateTime CreatedAt);
public sealed record ProposeEventRequest(Guid LocationId, string Title, string Description, DateTime OccurredAt);
public sealed record DecideEventRequest(string Decision, string? Note);

public sealed record CheckInDto(
    Guid Id,
    string UserId,
    Guid? GroupId,
    Guid? LocationId,
    double Latitude,
    double Longitude,
    DateTime CapturedAt,
    string Notes);
public sealed record CreateCheckInRequest(
    Guid? GroupId,
    Guid? LocationId,
    double Latitude,
    double Longitude,
    DateTime? CapturedAt,
    string? Notes);

public static class DtoMapping
{
    public static GroupDto ToDto(this Group g, int memberCount, string? callerRole, bool includeInvite)
        => new(g.Id, g.Name, g.Description, g.OwnerId, g.Visibility,
            includeInvite ? g.InviteCode : null, g.CreatedAt, memberCount, callerRole);

    public static MembershipDto ToDto(this GroupMembership m)
        => new(m.Id, m.GroupId, m.UserId, m.Role, m.JoinedAt);

    public static LocationDto ToDto(this Location l)
        => new(l.Id, l.GroupId, l.Name, l.Address, l.Latitude, l.Longitude,
            l.CreatedByUserId, l.Notes, l.CreatedAt);

    public static EventDto ToDto(this CanvasEvent e, string? locationName = null)
        => new(e.Id, e.GroupId, e.LocationId, locationName ?? e.Location?.Name,
            e.Title, e.Description, e.OccurredAt, e.Status, e.ProposedByUserId,
            e.DecidedByUserId, e.DecidedAt, e.DecisionNote, e.CreatedAt);

    public static CheckInDto ToDto(this CheckIn c)
        => new(c.Id, c.UserId, c.GroupId, c.LocationId, c.Latitude, c.Longitude,
            c.CapturedAt, c.Notes);
}
