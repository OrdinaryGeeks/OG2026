using OrdinaryGeeks.Arcade.Events;
using OrdinaryGeeks.Arcade.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

/// <summary>
/// Client-facing endpoint for publishing in-game events.
///
/// <para>
/// Authoritative source. A game submits events here (skill cast, enemy
/// killed, area entered, etc.); the server publishes them to the event bus
/// where the quest evaluator and other systems consume them. Server-side
/// emission of events (e.g. <c>quest.completed</c>) bypasses this endpoint
/// and publishes directly via <see cref="IGameEventBus"/>.
/// </para>
///
/// <para>
/// Trust model: anything a client emits is untrusted. The server validates
/// the player matches the authenticated user, but the rest of the payload
/// is taken at face value — a cheating client can claim to have killed an
/// enemy without doing so. For competitive games, server-authoritative
/// simulation is the answer; for solo / co-op games, this trust level is
/// acceptable.
/// </para>
/// </summary>
[ApiController]
[Route("api/arcade/v1/events")]
[Authorize]
public sealed class EventsController : ControllerBase
{
    private readonly IGameEventBus _bus;

    public EventsController(IGameEventBus bus)
    {
        _bus = bus;
    }

    public sealed record PublishRequest(
        string Kind,
        Guid? GameId,
        Guid? RoomId,
        Dictionary<string, object?>? Payload);

    /// <summary>
    /// Publish a single event. Returns 202 Accepted — the bus is buffered
    /// and side effects are observed asynchronously.
    /// </summary>
    [HttpPost]
    public IActionResult Publish([FromBody] PublishRequest req)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();

        if (string.IsNullOrWhiteSpace(req.Kind))
            return Problems.Validation("kind", "Required.");
        if (req.Kind.Length > 128)
            return Problems.Validation("kind", "Max length 128.");

        _bus.Publish(new GameEvent(
            Kind: req.Kind,
            PlayerId: playerId,
            GameId: req.GameId,
            RoomId: req.RoomId,
            Payload: req.Payload ?? new Dictionary<string, object?>(),
            At: DateTime.UtcNow
        ));

        return Accepted();
    }

    /// <summary>
    /// Publish a batch of events in one request. Useful for clients that
    /// queue events and flush periodically. Atomically validated, then
    /// enqueued in order.
    /// </summary>
    [HttpPost("batch")]
    public IActionResult PublishBatch([FromBody] PublishRequest[] events)
    {
        var playerId = User.GetPlayerId() ?? Guid.Empty;
        if (playerId == Guid.Empty) return Problems.Unauthorized();

        if (events is null) return Problems.Validation("body", "Required.");
        if (events.Length == 0) return Accepted();
        if (events.Length > 256)
            return Problems.Validation("events", "Max 256 per batch.");

        // Validate all first, then publish all — refuse if any are invalid
        // so callers don't end up with partial fan-out.
        for (int i = 0; i < events.Length; i++)
        {
            var e = events[i];
            if (string.IsNullOrWhiteSpace(e.Kind))
                return Problems.Validation($"events[{i}].kind", "Required.");
            if (e.Kind.Length > 128)
                return Problems.Validation($"events[{i}].kind", "Max length 128.");
        }

        foreach (var e in events)
        {
            _bus.Publish(new GameEvent(
                Kind: e.Kind,
                PlayerId: playerId,
                GameId: e.GameId,
                RoomId: e.RoomId,
                Payload: e.Payload ?? new Dictionary<string, object?>(),
                At: DateTime.UtcNow
            ));
        }

        return Accepted();
    }
}
