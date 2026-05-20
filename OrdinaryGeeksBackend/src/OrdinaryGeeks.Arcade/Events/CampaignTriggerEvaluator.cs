using System.Text.Json;
using System.Text.Json.Nodes;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrdinaryGeeks.Arcade.Events;

/// <summary>
/// Server-side evaluator that advances <see cref="CampaignProgress"/>
/// chapters based on incoming game events.
///
/// <para>
/// Subscribes to the event bus on startup. On each event, looks up the
/// active campaigns for the (player, game, room) tuple, finds the
/// next-pending chapter (one whose trigger condition has not yet been
/// satisfied), and decides whether this event advances it.
/// </para>
///
/// <para>
/// Trigger conditions supported (matching <c>CampaignDefinition.schema.json</c>):
/// <list type="bullet">
///   <item><c>questCompleted</c>: event kind <c>quest.completed</c>, payload
///   <c>questId</c> matches <c>triggerCondition.value</c>.</item>
///   <item><c>eventFired</c>: event kind equals <c>triggerCondition.value</c>
///   directly. The catch-all — any custom event the game emits can drive
///   chapter advancement.</item>
///   <item><c>mapEntered</c>: event kind <c>area.entered</c>, payload
///   <c>mapId</c> matches <c>triggerCondition.value</c>.</item>
///   <item><c>playerLevel</c>: event kind <c>stat.reached</c>, payload
///   <c>statId == "level"</c>, <c>value</c> &gt;= the integer encoded in
///   <c>triggerCondition.value</c>.</item>
///   <item><c>custom</c>: logged and skipped. A game-specific evaluator
///   subscribes alongside this one to handle custom predicates.</item>
/// </list>
/// </para>
///
/// <para>
/// Chapter semantics. The campaign progress table stores one row per
/// chapter the player has *reached* — a history trail rather than a single
/// "current chapter" pointer. The first chapter has no trigger condition
/// (it's the entry point, created by the start endpoint); subsequent
/// chapters advance when this evaluator sees a matching event. Advancement
/// inserts a new row for the next chapter and stamps <c>CompletedAt</c> on
/// the previous one. When the new row corresponds to the *last* chapter
/// defined in the envelope, the evaluator also stamps its own
/// <c>CompletedAt</c> immediately — the campaign is finished.
/// </para>
///
/// <para>
/// Concurrency: the bus drain loop is single-reader, so each campaign
/// advancement is its own read-modify-write. Two-instance deploys sharing
/// a DB could race; the absence of a row version on
/// <see cref="CampaignProgress"/> means we can't catch that today. Listed
/// as a caveat.
/// </para>
/// </summary>
public sealed class CampaignTriggerEvaluator : IHostedService, IDisposable
{
    private readonly IGameEventBus _bus;
    private readonly IServiceProvider _services;
    private readonly ILogger<CampaignTriggerEvaluator> _log;

    private IDisposable? _subscription;

    public CampaignTriggerEvaluator(
        IGameEventBus bus,
        IServiceProvider services,
        ILogger<CampaignTriggerEvaluator> log)
    {
        _bus = bus;
        _services = services;
        _log = log;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _subscription = _bus.Subscribe(HandleAsync);
        _log.LogInformation("CampaignTriggerEvaluator subscribed to event bus.");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _subscription?.Dispose();
        _subscription = null;
        return Task.CompletedTask;
    }

    public void Dispose() => _subscription?.Dispose();

    internal async Task HandleAsync(GameEvent evt, CancellationToken ct)
    {
        if (evt.GameId is null)
        {
            // Campaign progression is per-game; ignore game-less events.
            return;
        }

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArcadeDbContext>();

        // Find campaigns this player is currently enrolled in for this game
        // + room. A "currently enrolled" campaign has at least one
        // CampaignProgress row and no row with CompletedAt set on the LAST
        // chapter (that's the campaign-complete sentinel).
        //
        // Cheap query: get the latest row per campaign for this player. We
        // then filter by "the campaign as a whole isn't completed" in
        // memory; the row count per player is small.
        var progressRows = await db.CampaignProgress
            .Where(cp => cp.PlayerId == evt.PlayerId
                      && cp.GameId == evt.GameId
                      && cp.RoomId == evt.RoomId)
            .ToListAsync(ct);

        if (progressRows.Count == 0) return;

        // Group by campaign id; for each group find the latest chapter.
        var byCampaign = progressRows
            .GroupBy(cp => cp.CampaignId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(cp => cp.UpdatedAt).ToList());

        // Bulk-load campaign definitions referenced by these active rows.
        var campaignIds = byCampaign.Keys.ToArray();
        var defs = await db.DataFiles.AsNoTracking()
            .Where(df => df.GameId == evt.GameId
                      && df.Kind == "CampaignDefinition"
                      && campaignIds.Contains(df.EnvelopeId))
            .ToListAsync(ct);
        var defsByCampaignId = defs.ToDictionary(d => d.EnvelopeId, d => d);

        foreach (var (campaignId, history) in byCampaign)
        {
            if (!defsByCampaignId.TryGetValue(campaignId, out var def))
            {
                // Definition was deleted while progress exists; skip.
                continue;
            }

            // Campaign already finished? (Latest row has CompletedAt set and
            // is the final chapter.)
            var latest = history.First();
            if (latest.CompletedAt is not null && IsLastChapter(def.PayloadJson, latest.ChapterId))
            {
                continue;
            }

            try
            {
                if (TryAdvance(db, def.PayloadJson, history, evt))
                {
                    // SaveChanges happens once for all advancements per
                    // event — slightly more efficient and atomic per event.
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex,
                    "Campaign evaluator failed for player {PlayerId} campaign {CampaignId}; skipping.",
                    evt.PlayerId, campaignId);
            }
        }

        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Determines whether the next chapter after <paramref name="history"/>'s
    /// latest entry should advance based on <paramref name="evt"/>. If yes,
    /// stamps <c>CompletedAt</c> on the previous chapter (if not already)
    /// and inserts a new <see cref="CampaignProgress"/> row.
    ///
    /// <para>Returns true iff a row was added or modified.</para>
    /// </summary>
    private static bool TryAdvance(
        ArcadeDbContext db,
        string envelopePayloadJson,
        List<CampaignProgress> history,
        GameEvent evt)
    {
        var chapters = ExtractChapters(envelopePayloadJson);
        if (chapters is null || chapters.Count == 0) return false;

        // Determine the index of the chapter the player is currently on.
        var latest = history.First();
        var currentIdx = -1;
        for (int i = 0; i < chapters.Count; i++)
        {
            if (chapters[i]["id"]?.GetValue<string>() == latest.ChapterId)
            {
                currentIdx = i;
                break;
            }
        }
        if (currentIdx == -1)
        {
            // Current chapter id doesn't appear in the definition. Could
            // happen if a chapter was removed from the envelope after the
            // player started; not actionable here.
            return false;
        }
        if (currentIdx >= chapters.Count - 1)
        {
            // Already on the last chapter — nothing further to advance to.
            // The campaign-complete sentinel is set elsewhere (start
            // endpoint when the campaign has only one chapter, or when we
            // advance INTO the last chapter below).
            return false;
        }

        // Look at the next chapter's trigger condition. If it matches the
        // event, advance.
        var nextChapter = chapters[currentIdx + 1];
        var trigger = nextChapter["triggerCondition"]?.AsObject();
        if (trigger is null)
        {
            // No trigger means the chapter cannot advance via events. A
            // game might intentionally gate a chapter on an admin action
            // or a campaign-specific evaluator. Skip silently.
            return false;
        }

        if (!Matches(trigger, evt)) return false;

        var nextChapterId = nextChapter["id"]?.GetValue<string>();
        if (string.IsNullOrEmpty(nextChapterId)) return false;

        // Stamp completion on the previous chapter (if not already stamped).
        var now = DateTime.UtcNow;
        if (latest.CompletedAt is null)
        {
            latest.CompletedAt = now;
            latest.UpdatedAt = now;
        }

        // Idempotency: if the next chapter row already exists (e.g. two
        // matching events arrived during the same drain pass), skip the
        // duplicate insert.
        if (history.Any(h => h.ChapterId == nextChapterId))
        {
            return true;        // The completion stamp above is still meaningful.
        }

        var newRow = new CampaignProgress
        {
            PlayerId = latest.PlayerId,
            GameId = latest.GameId,
            CampaignId = latest.CampaignId,
            ChapterId = nextChapterId,
            RoomId = latest.RoomId,
            SeenByPlayer = false,
            UpdatedAt = now,
        };

        // If the new chapter is the last one, stamp its CompletedAt too —
        // the campaign is finished.
        if (currentIdx + 1 == chapters.Count - 1)
        {
            newRow.CompletedAt = now;
        }

        db.CampaignProgress.Add(newRow);
        return true;
    }

    /// <summary>
    /// Returns true iff <paramref name="trigger"/> (the
    /// <c>triggerCondition</c> object) is satisfied by <paramref name="evt"/>.
    /// </summary>
    private static bool Matches(JsonObject trigger, GameEvent evt)
    {
        var kind = trigger["kind"]?.GetValue<string>();
        var value = trigger["value"]?.GetValue<string>();
        if (kind is null) return false;

        return kind switch
        {
            "questCompleted" => evt.Kind == EventKinds.QuestCompleted
                                && value is not null
                                && AsString(evt.Payload.GetValueOrDefault("questId")) == value,

            "eventFired" => value is not null && evt.Kind == value,

            "mapEntered" => evt.Kind == EventKinds.AreaEntered
                            && value is not null
                            && AsString(evt.Payload.GetValueOrDefault("mapId")) == value,

            "playerLevel" => evt.Kind == EventKinds.StatReached
                             && AsString(evt.Payload.GetValueOrDefault("statId")) == "level"
                             && value is not null
                             && int.TryParse(value, out var required)
                             && TryAsDouble(evt.Payload.GetValueOrDefault("value"), out var actual)
                             && actual >= required,

            "custom" => false,    // Game-specific evaluator handles these.

            _ => false,
        };
    }

    /// <summary>
    /// Reads chapter objects from a CampaignDefinition envelope. Returns
    /// null if the payload is malformed.
    /// </summary>
    /// <remarks>
    /// Public so <c>CampaignProgressController.Start</c> can re-use the
    /// envelope parsing without duplicating logic. The result is a list of
    /// <see cref="JsonObject"/> rather than a typed record because the
    /// chapter shape includes optional/extensible fields (per-world
    /// messages, custom triggers) that don't all need to round-trip
    /// through C# types.
    /// </remarks>
    public static List<JsonObject>? ExtractChapters(string envelopePayloadJson)
    {
        var node = JsonNode.Parse(envelopePayloadJson)?.AsObject();
        if (node is null) return null;
        var data = node["data"] is JsonObject d ? d : node;
        var chapters = data["chapters"]?.AsArray();
        if (chapters is null) return null;
        var list = new List<JsonObject>(chapters.Count);
        foreach (var c in chapters)
        {
            if (c is JsonObject co) list.Add(co);
        }
        return list;
    }

    /// <summary>True iff <paramref name="chapterId"/> is the last chapter in the definition.</summary>
    public static bool IsLastChapter(string envelopePayloadJson, string chapterId)
    {
        var chapters = ExtractChapters(envelopePayloadJson);
        if (chapters is null || chapters.Count == 0) return false;
        return chapters[^1]["id"]?.GetValue<string>() == chapterId;
    }

    private static bool TryAsDouble(object? o, out double v)
    {
        switch (o)
        {
            case double d: v = d; return true;
            case float f: v = f; return true;
            case int i: v = i; return true;
            case long l: v = l; return true;
            case JsonElement je when je.ValueKind == JsonValueKind.Number && je.TryGetDouble(out var jd):
                v = jd; return true;
            case string s when double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sd):
                v = sd; return true;
            default: v = 0; return false;
        }
    }

    /// <summary>
    /// Reads a value as a string. <c>System.Text.Json</c> deserializes
    /// <c>Dictionary&lt;string, object?&gt;</c> values as <see cref="JsonElement"/>;
    /// calling <see cref="object.ToString"/> on a string element includes
    /// surrounding quotes which silently breaks equality. This helper
    /// normalizes both <see cref="JsonElement"/> strings and raw strings.
    /// </summary>
    private static string? AsString(object? o)
    {
        return o switch
        {
            null => null,
            string s => s,
            JsonElement je when je.ValueKind == JsonValueKind.String => je.GetString(),
            _ => o.ToString(),
        };
    }
}
