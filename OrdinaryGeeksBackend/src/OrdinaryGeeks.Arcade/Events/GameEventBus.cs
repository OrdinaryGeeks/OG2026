using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrdinaryGeeks.Arcade.Events;

/// <summary>
/// A canonical in-game event published by a client (skill cast, enemy killed,
/// etc.) or by a server-side evaluator (quest completed). Events are the
/// substrate every runtime system reads from: quest progress, campaign
/// triggers, save-on-event, telemetry, achievement evaluators.
///
/// <para>
/// Payload is intentionally untyped (<c>IReadOnlyDictionary&lt;string, object?&gt;</c>)
/// rather than discriminated. Games extend the event taxonomy with their own
/// kinds; we can't lock the payload at compile time without giving up
/// extensibility. The canonical kinds (see <see cref="EventKinds"/>) have
/// documented payload shapes that the standard evaluators rely on.
/// </para>
///
/// <para>
/// <c>At</c> is the wall-clock time the event was created. The evaluator
/// processes events in publish order regardless; <c>At</c> is preserved for
/// telemetry and replay use, not for ordering.
/// </para>
/// </summary>
public sealed record GameEvent(
    string Kind,
    Guid PlayerId,
    Guid? GameId,
    Guid? RoomId,
    IReadOnlyDictionary<string, object?> Payload,
    DateTime At
);

/// <summary>
/// Canonical event kinds. Game-specific kinds are allowed alongside these;
/// evaluators ignore kinds they don't recognize.
/// </summary>
public static class EventKinds
{
    /// <summary>Payload: <c>{ entityId: string, damageDealtBy?: string }</c>.</summary>
    public const string EnemyKilled  = "enemy.killed";

    /// <summary>Payload: <c>{ itemId: string, qty?: int }</c>.</summary>
    public const string ItemAcquired = "item.acquired";

    /// <summary>Payload: <c>{ skillId: string, targetId?: string }</c>.</summary>
    public const string SkillCast    = "skill.cast";

    /// <summary>Payload: <c>{ npcId: string, dialogueNodeId?: string }</c>.</summary>
    public const string NpcTalked    = "npc.talked";

    /// <summary>Payload: <c>{ mapId: string, poiId?: string }</c>.</summary>
    public const string AreaEntered  = "area.entered";

    /// <summary>Payload: <c>{ statId: string, value: number }</c>.</summary>
    public const string StatReached  = "stat.reached";

    /// <summary>Emitted by the quest evaluator on completion. Payload: <c>{ questId: string }</c>.</summary>
    public const string QuestCompleted = "quest.completed";

    public static readonly IReadOnlySet<string> Canonical = new HashSet<string>
    {
        EnemyKilled, ItemAcquired, SkillCast, NpcTalked,
        AreaEntered, StatReached, QuestCompleted,
    };
}

/// <summary>
/// Pub/sub for in-game events. Used by quest progress, campaign triggers,
/// save-on-event, telemetry, and game-specific evaluators.
///
/// <para>
/// Coherence model: events are buffered and drained asynchronously by a
/// hosted service (<see cref="EventBusDrainService"/>). Subscribers are
/// invoked in registration order, in a try/catch so a misbehaving subscriber
/// doesn't take the publisher down. The drain loop preserves event order
/// globally.
/// </para>
///
/// <para>
/// Why buffered drain over inline fan-out: subscribers do real work
/// (database writes, in particular), and we don't want a publisher's
/// <c>SaveChangesAsync</c> to block on an evaluator's <c>SaveChangesAsync</c>.
/// The trade-off is a small visibility delay (typically a tick) between
/// publish and observed effect.
/// </para>
/// </summary>
public interface IGameEventBus
{
    /// <summary>Enqueue an event for processing. Non-blocking, fire-and-forget.</summary>
    void Publish(GameEvent evt);

    /// <summary>
    /// Register a handler. The returned <see cref="IDisposable"/> unregisters
    /// the handler when disposed. Handlers are invoked in registration order
    /// during drain.
    /// </summary>
    IDisposable Subscribe(Func<GameEvent, CancellationToken, Task> handler);
}

/// <summary>
/// Single-process implementation of <see cref="IGameEventBus"/> backed by a
/// <see cref="System.Threading.Channels.Channel"/>. Adequate for a single
/// API instance; scaling to multiple instances would require swapping this
/// for a Redis Streams or SignalR-based bridge.
///
/// <para>
/// Bounded channel with capacity 4096. If we ever fill it, publish drops
/// the event and logs a warning rather than blocking the publisher — the
/// publisher path is typically a controller endpoint, and blocking there
/// is worse than dropping telemetry.
/// </para>
/// </summary>
public sealed class InProcessEventBus : IGameEventBus
{
    private const int Capacity = 4096;

    private readonly Channel<GameEvent> _channel = Channel.CreateBounded<GameEvent>(
        new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,    // drained by one hosted service
            SingleWriter = false,   // publishers from multiple threads
        });

    private readonly List<Func<GameEvent, CancellationToken, Task>> _handlers = new();
    private readonly object _handlersLock = new();
    private readonly ILogger<InProcessEventBus> _log;

    public InProcessEventBus(ILogger<InProcessEventBus> log)
    {
        _log = log;
    }

    public void Publish(GameEvent evt)
    {
        if (!_channel.Writer.TryWrite(evt))
        {
            // Bounded channel full. The publisher must not block, so we
            // drop and log. If this fires in production, the drain service
            // is too slow — increase capacity or add a second drain worker.
            _log.LogWarning("GameEvent bus full; dropped event {Kind} for player {PlayerId}.",
                evt.Kind, evt.PlayerId);
        }
    }

    public IDisposable Subscribe(Func<GameEvent, CancellationToken, Task> handler)
    {
        lock (_handlersLock)
        {
            _handlers.Add(handler);
        }
        return new Subscription(this, handler);
    }

    /// <summary>Called by <see cref="EventBusDrainService"/>; do not invoke directly.</summary>
    internal async Task DrainAsync(CancellationToken ct)
    {
        await foreach (var evt in _channel.Reader.ReadAllAsync(ct))
        {
            // Snapshot handlers under the lock; invoke outside it so a slow
            // handler doesn't block subscribe/unsubscribe.
            Func<GameEvent, CancellationToken, Task>[] snapshot;
            lock (_handlersLock)
            {
                snapshot = _handlers.ToArray();
            }
            foreach (var h in snapshot)
            {
                try
                {
                    await h(evt, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, "GameEvent handler threw for {Kind}; continuing.", evt.Kind);
                }
            }
        }
    }

    private sealed class Subscription : IDisposable
    {
        private readonly InProcessEventBus _bus;
        private readonly Func<GameEvent, CancellationToken, Task> _h;
        public Subscription(InProcessEventBus bus, Func<GameEvent, CancellationToken, Task> h)
        { _bus = bus; _h = h; }
        public void Dispose()
        {
            lock (_bus._handlersLock) { _bus._handlers.Remove(_h); }
        }
    }
}

/// <summary>
/// Background service that drives the event bus drain loop. Registered once
/// at startup; runs until the host shuts down.
/// </summary>
public sealed class EventBusDrainService : BackgroundService
{
    private readonly InProcessEventBus _bus;
    private readonly ILogger<EventBusDrainService> _log;

    public EventBusDrainService(IGameEventBus bus, ILogger<EventBusDrainService> log)
    {
        // Tightly coupled to the in-process implementation — the drain loop
        // is implementation-specific. If we swap to a different transport
        // (Redis, etc.), this whole service goes away.
        _bus = (InProcessEventBus)bus;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _log.LogInformation("EventBus drain loop started.");
        try
        {
            await _bus.DrainAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        catch (Exception ex)
        {
            _log.LogCritical(ex, "EventBus drain loop crashed; events will not be processed.");
            // Re-throwing would crash the host; logging is enough for now.
            // A real production deploy should treat this as a fatal liveness
            // failure and restart the process.
        }
        _log.LogInformation("EventBus drain loop stopped.");
    }
}
