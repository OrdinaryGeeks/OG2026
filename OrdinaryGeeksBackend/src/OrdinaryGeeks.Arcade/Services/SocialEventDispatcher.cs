using OrdinaryGeeks.Arcade.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace OrdinaryGeeks.Arcade.Services;

/// <summary>
/// Wraps SignalR fan-out for social events. Controllers call into this rather
/// than reaching into <see cref="IHubContext{ChatHub}"/> directly so the
/// channel naming and event shape are in one place.
///
/// Delivery semantics:
///   - Best-effort. If the recipient has no live SignalR connection at this
///     moment, the event is dropped. There is no offline notification queue.
///   - Personal groups are joined automatically by the hub on connect
///     (group name "player:{playerId}"); guild groups must be joined by the
///     client via JoinChannel("guild:{guildId}") today — wiring guild groups
///     into OnConnectedAsync is the open TODO in ChatHub. Until that ships,
///     guild fan-out reaches all currently-subscribed members but not those
///     who haven't joined the guild channel.
/// </summary>
public class SocialEventDispatcher
{
    private readonly IHubContext<ChatHub> _hub;

    public SocialEventDispatcher(IHubContext<ChatHub> hub)
    {
        _hub = hub;
    }

    /// <summary>
    /// Sends a SocialEventDto to the given player's personal group.
    /// The hub's OnConnectedAsync auto-subscribes each connection to
    /// "player:{playerId}", so this reaches every device the player has online.
    /// </summary>
    public virtual Task ToPlayerAsync(Guid playerId, string kind, Guid actorId, Guid? subjectId, object payload)
    {
        return _hub.Clients.Group($"player:{playerId}").SendAsync(
            "OnSocialEvent",
            new
            {
                kind,
                actorId,
                subjectId,
                payload
            });
    }

    /// <summary>Fan out to every connection currently subscribed to "guild:{guildId}".</summary>
    public virtual Task ToGuildAsync(Guid guildId, string kind, Guid actorId, Guid? subjectId, object payload)
    {
        return _hub.Clients.Group($"guild:{guildId}").SendAsync(
            "OnSocialEvent",
            new
            {
                kind,
                actorId,
                subjectId,
                payload
            });
    }
}
