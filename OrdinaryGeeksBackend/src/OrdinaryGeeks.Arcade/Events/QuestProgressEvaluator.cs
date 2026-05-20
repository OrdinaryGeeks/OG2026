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
/// Server-side evaluator that subscribes to the event bus and advances
/// <see cref="QuestProgress"/> rows in response.
///
/// <para>
/// Loads <c>QuestDefinition</c> envelopes lazily from the DataFiles store
/// (cached per-game in-memory for a session) and walks each step in the
/// definition to decide whether an incoming event matches. State is encoded
/// in <see cref="QuestProgress.StepProgressJson"/> as a dictionary keyed by
/// step id.
/// </para>
///
/// <para>
/// Step types and what each one consumes:
/// <list type="bullet">
///   <item><c>eventCount</c>: matches <c>{ eventKey, count }</c>. Increments
///   a counter on every event whose <c>Kind</c> matches <c>eventKey</c>;
///   completes when the counter reaches <c>count</c>.</item>
///   <item><c>eventOnce</c>: matches <c>{ eventKey }</c>. Completes on the
///   first matching event.</item>
///   <item><c>stat</c>: matches the <see cref="EventKinds.StatReached"/>
///   event against a <c>predicate</c> JSON object. Supported comparator
///   shapes (in priority order):
///   <c>{ statId, between: [min, max] }</c> (inclusive range),
///   <c>{ statId, eq }</c> (exact equality with floating-point tolerance),
///   <c>{ statId, gte }</c> (greater-than-or-equal — the original form),
///   <c>{ statId, lte }</c> (less-than-or-equal).
///   At least one comparator must be present; if multiple are set, the
///   first one in this priority order wins. <c>between</c> can also be
///   authored as <c>{ min, max }</c> for readability.</item>
///   <item><c>custom</c>: logged as unsupported. A game-specific evaluator
///   should subscribe alongside this one to handle custom predicates.</item>
/// </list>
/// </para>
///
/// <para>
/// Concurrency: the evaluator processes events serially within an instance
/// (the bus drain loop is single-reader). Across two API instances sharing
/// one database, however, the same player could fire matching events on
/// both at once. EF Core's row version on <see cref="QuestProgress.RowVersion"/>
/// catches the race at <c>SaveChangesAsync</c> time; the evaluator catches
/// <see cref="DbUpdateConcurrencyException"/>, reloads the conflicted rows
/// with a fresh scope, and retries up to <see cref="MaxRetryAttempts"/>
/// times before logging and dropping the event. Derived
/// <c>quest.completed</c> events are only published after a successful save,
/// so they aren't double-emitted under retry.
/// </para>
/// </summary>
public sealed class QuestProgressEvaluator : IHostedService, IDisposable
{
    /// <summary>
    /// Total attempts (initial + retries) before the evaluator gives up on
    /// a single event under <see cref="DbUpdateConcurrencyException"/>. Set
    /// at 3 so transient races resolve in two retries; a third conflict
    /// suggests a real bug (or a stuck-in-conflict pair) and should surface.
    /// </summary>
    internal const int MaxRetryAttempts = 3;

    private readonly IGameEventBus _bus;
    private readonly IServiceProvider _services;
    private readonly ILogger<QuestProgressEvaluator> _log;

    private IDisposable? _subscription;

    public QuestProgressEvaluator(
        IGameEventBus bus,
        IServiceProvider services,
        ILogger<QuestProgressEvaluator> log)
    {
        _bus = bus;
        _services = services;
        _log = log;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _subscription = _bus.Subscribe(HandleAsync);
        _log.LogInformation("QuestProgressEvaluator subscribed to event bus.");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _subscription?.Dispose();
        _subscription = null;
        return Task.CompletedTask;
    }

    public void Dispose() => _subscription?.Dispose();

    /// <summary>
    /// Entry point invoked by the event-bus drain loop. Wraps the per-event
    /// scope creation + database write in a retry loop bounded by
    /// <see cref="MaxRetryAttempts"/>: on
    /// <see cref="DbUpdateConcurrencyException"/> we discard the scope,
    /// open a fresh one, and re-read the conflicted state before re-applying
    /// the event. Derived <c>quest.completed</c> events are published only
    /// after a successful save, so a retry never double-publishes.
    /// </summary>
    internal async Task HandleAsync(GameEvent evt, CancellationToken ct)
    {
        if (evt.GameId is null)
        {
            // Game-less events (e.g. global telemetry) can't advance quest
            // progress — quests are per-game.
            return;
        }

        for (int attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            try
            {
                var newlyCompleted = await TryHandleOnce(evt, ct);
                // Success path: publish derived events outside the scope so
                // a subscriber's failure can't poison the save.
                foreach (var questId in newlyCompleted)
                {
                    _bus.Publish(new GameEvent(
                        Kind: EventKinds.QuestCompleted,
                        PlayerId: evt.PlayerId,
                        GameId: evt.GameId,
                        RoomId: evt.RoomId,
                        Payload: new Dictionary<string, object?> { ["questId"] = questId },
                        At: DateTime.UtcNow
                    ));
                }
                return;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // Retry up to MaxRetryAttempts - 1 times; on the final failure
                // log at error level and return gracefully so the bus drain
                // loop isn't poisoned. The event is dropped (the next event
                // for the same player will pick up from current DB state).
                if (attempt < MaxRetryAttempts)
                {
                    _log.LogWarning(ex,
                        "Concurrency conflict advancing quest progress (attempt {Attempt}/{Max}); retrying with fresh state.",
                        attempt, MaxRetryAttempts);
                    continue;
                }
                _log.LogError(ex,
                    "Quest evaluator gave up after {Max} retries on a sustained concurrency conflict; event dropped. Kind={Kind} PlayerId={PlayerId} GameId={GameId}.",
                    MaxRetryAttempts, evt.Kind, evt.PlayerId, evt.GameId);
                return;
            }
        }
    }

    /// <summary>
    /// Single-attempt body for <see cref="HandleAsync"/>. Creates a fresh
    /// scope, reads quest progress + definitions, applies the event, saves,
    /// and returns the list of quest ids that newly completed. Throws
    /// <see cref="DbUpdateConcurrencyException"/> on a save conflict; the
    /// caller's retry loop catches and re-invokes.
    /// </summary>
    private async Task<List<string>> TryHandleOnce(GameEvent evt, CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArcadeDbContext>();

        // Load all in-progress quests for this player + game. There won't be
        // many (a typical game has fewer than ~20 active quests per player).
        var progresses = await db.QuestProgress
            .Where(qp => qp.PlayerId == evt.PlayerId
                      && qp.GameId == evt.GameId
                      && qp.CompletedAt == null)
            .ToListAsync(ct);

        if (progresses.Count == 0) return new List<string>();

        // Bulk-load the quest definitions referenced by these progresses.
        // QuestProgress.QuestId is the envelope id (logical slug); we look
        // it up in DataFiles. One round-trip for all of them.
        var questIds = progresses.Select(p => p.QuestId).Distinct().ToArray();
        var defs = await db.DataFiles.AsNoTracking()
            .Where(df => df.GameId == evt.GameId
                      && df.Kind == "QuestDefinition"
                      && questIds.Contains(df.EnvelopeId))
            .ToListAsync(ct);
        var defsByQuestId = defs.ToDictionary(d => d.EnvelopeId, d => d);

        var newlyCompleted = new List<string>();

        foreach (var qp in progresses)
        {
            if (!defsByQuestId.TryGetValue(qp.QuestId, out var def))
            {
                // Definition vanished (deleted / soft-deleted) while progress
                // exists. Don't fail — the player can still see their state;
                // a future admin action can clean up orphans.
                continue;
            }

            try
            {
                if (TryAdvance(qp, ExtractData(def.PayloadJson), evt))
                {
                    qp.UpdatedAt = DateTime.UtcNow;
                    if (IsComplete(qp.StepProgressJson))
                    {
                        qp.CompletedAt = DateTime.UtcNow;
                        newlyCompleted.Add(qp.QuestId);
                    }
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex,
                    "Quest evaluator failed for player {PlayerId} quest {QuestId}; skipping this event.",
                    qp.PlayerId, qp.QuestId);
            }
        }

        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
        }

        return newlyCompleted;
    }

    /// <summary>
    /// Extracts the <c>data</c> subtree of an envelope's <c>PayloadJson</c>.
    /// Envelopes are <c>{ $schema, kind, id, version, data: {...} }</c>; the
    /// QuestDefinition shape lives in <c>data</c>. Falls back to returning
    /// the input if it doesn't look enveloped (for unit-test convenience).
    /// </summary>
    private static string ExtractData(string payloadJson)
    {
        var node = JsonNode.Parse(payloadJson);
        if (node is JsonObject obj && obj["data"] is JsonObject dataObj)
        {
            return dataObj.ToJsonString();
        }
        return payloadJson;
    }

    /// <summary>
    /// Advances step state for a single quest based on an incoming event.
    /// Returns true if any step state was modified.
    /// </summary>
    /// <remarks>
    /// Step state JSON shape:
    /// <code>
    /// {
    ///   "step1": { "type": "eventCount", "count": 3, "target": 5, "completed": false },
    ///   "step2": { "type": "eventOnce", "completed": true }
    /// }
    /// </code>
    /// The evaluator does not invent steps — it only advances steps that
    /// already exist in the progress JSON. <see cref="QuestStarter.Initialize"/>
    /// populates the initial state from the QuestDefinition.
    /// </remarks>
    private static bool TryAdvance(QuestProgress qp, string definitionJson, GameEvent evt)
    {
        var defNode = JsonNode.Parse(definitionJson)?.AsObject();
        if (defNode is null) return false;

        var stepDefs = defNode["steps"]?.AsArray();
        if (stepDefs is null) return false;

        var stateNode = JsonNode.Parse(qp.StepProgressJson)?.AsObject() ?? new JsonObject();
        bool dirty = false;

        foreach (var stepDef in stepDefs)
        {
            if (stepDef is not JsonObject sd) continue;
            var stepId = sd["id"]?.GetValue<string>();
            if (string.IsNullOrEmpty(stepId)) continue;

            var stepState = stateNode[stepId]?.AsObject();
            if (stepState is null) continue;          // Not initialized → skip.
            if (stepState["completed"]?.GetValue<bool>() == true) continue;

            var stepType = sd["type"]?.GetValue<string>();
            if (string.IsNullOrEmpty(stepType)) continue;

            switch (stepType)
            {
                // ----- Canonical schema step types (QuestDefinition.schema.json) -----

                case "kill":
                    // Matches enemy.killed where the killed entity's id == targetId.
                    // Accumulates count, completes when reaching step.count.
                    {
                        if (evt.Kind != EventKinds.EnemyKilled) break;
                        var targetId = sd["targetId"]?.GetValue<string>();
                        if (string.IsNullOrEmpty(targetId)) break;
                        if (!evt.Payload.TryGetValue("entityId", out var entityIdObj)) break;
                        if (AsString(entityIdObj) != targetId) break;

                        var current = stepState["count"]?.GetValue<int>() ?? 0;
                        var target = stepState["target"]?.GetValue<int>()
                                     ?? sd["count"]?.GetValue<int>() ?? 1;
                        var next = current + 1;
                        stepState["count"] = next;
                        if (next >= target) stepState["completed"] = true;
                        dirty = true;
                        break;
                    }

                case "talkTo":
                    // Matches npc.talked where the npc's id == targetId. One-shot.
                    {
                        if (evt.Kind != EventKinds.NpcTalked) break;
                        var targetId = sd["targetId"]?.GetValue<string>();
                        if (string.IsNullOrEmpty(targetId)) break;
                        if (!evt.Payload.TryGetValue("npcId", out var npcIdObj)) break;
                        if (AsString(npcIdObj) != targetId) break;

                        stepState["completed"] = true;
                        dirty = true;
                        break;
                    }

                case "reach":
                    // Matches area.entered where mapId or poiId == targetId. One-shot.
                    // Tries poiId first (more specific), then falls back to mapId.
                    {
                        if (evt.Kind != EventKinds.AreaEntered) break;
                        var targetId = sd["targetId"]?.GetValue<string>();
                        if (string.IsNullOrEmpty(targetId)) break;

                        var matched = false;
                        if (evt.Payload.TryGetValue("poiId", out var poiIdObj)
                            && AsString(poiIdObj) == targetId)
                        {
                            matched = true;
                        }
                        else if (evt.Payload.TryGetValue("mapId", out var mapIdObj)
                            && AsString(mapIdObj) == targetId)
                        {
                            matched = true;
                        }
                        if (!matched) break;

                        stepState["completed"] = true;
                        dirty = true;
                        break;
                    }

                case "collect":
                    // Matches item.acquired where itemId == targetId. Accumulates qty.
                    {
                        if (evt.Kind != EventKinds.ItemAcquired) break;
                        var targetId = sd["targetId"]?.GetValue<string>();
                        if (string.IsNullOrEmpty(targetId)) break;
                        if (!evt.Payload.TryGetValue("itemId", out var itemIdObj)) break;
                        if (AsString(itemIdObj) != targetId) break;

                        // Items have an optional qty in the payload (default 1).
                        var qty = 1;
                        if (evt.Payload.TryGetValue("qty", out var qtyObj)
                            && TryAsDouble(qtyObj, out var qd))
                        {
                            qty = Math.Max(1, (int)qd);
                        }

                        var current = stepState["count"]?.GetValue<int>() ?? 0;
                        var target = stepState["target"]?.GetValue<int>()
                                     ?? sd["count"]?.GetValue<int>() ?? 1;
                        var next = current + qty;
                        stepState["count"] = next;
                        if (next >= target) stepState["completed"] = true;
                        dirty = true;
                        break;
                    }

                case "useSkill":
                    // Matches skill.cast where skillId == targetId. Accumulates if count > 1,
                    // otherwise one-shot.
                    {
                        if (evt.Kind != EventKinds.SkillCast) break;
                        var targetId = sd["targetId"]?.GetValue<string>();
                        if (string.IsNullOrEmpty(targetId)) break;
                        if (!evt.Payload.TryGetValue("skillId", out var skillIdObj)) break;
                        if (AsString(skillIdObj) != targetId) break;

                        var current = stepState["count"]?.GetValue<int>() ?? 0;
                        var target = stepState["target"]?.GetValue<int>()
                                     ?? sd["count"]?.GetValue<int>() ?? 1;
                        var next = current + 1;
                        stepState["count"] = next;
                        if (next >= target) stepState["completed"] = true;
                        dirty = true;
                        break;
                    }

                // ----- Back-compat: original abstract step types -----
                // Kept so the older tests and any envelopes that authored these
                // pre-schema-fix continue to work. The canonical types above are
                // preferred for new content.

                case "eventCount":
                    {
                        var key = sd["eventKey"]?.GetValue<string>();
                        if (key is null || key != evt.Kind) break;
                        var current = stepState["count"]?.GetValue<int>() ?? 0;
                        var target = stepState["target"]?.GetValue<int>()
                                     ?? sd["count"]?.GetValue<int>() ?? 1;
                        var next = current + 1;
                        stepState["count"] = next;
                        if (next >= target) stepState["completed"] = true;
                        dirty = true;
                        break;
                    }
                case "eventOnce":
                    {
                        var key = sd["eventKey"]?.GetValue<string>();
                        if (key is null || key != evt.Kind) break;
                        stepState["completed"] = true;
                        dirty = true;
                        break;
                    }
                case "stat":
                    {
                        if (evt.Kind != EventKinds.StatReached) break;
                        var pred = sd["predicate"]?.AsObject();
                        if (pred is null) break;
                        var statId = pred["statId"]?.GetValue<string>();
                        if (statId is null) break;
                        if (!evt.Payload.TryGetValue("statId", out var evtStatId)) break;
                        if (AsString(evtStatId) != statId) break;
                        if (!evt.Payload.TryGetValue("value", out var valObj)) break;
                        if (!TryAsDouble(valObj, out var val)) break;
                        if (EvaluateStatPredicate(pred, val))
                        {
                            stepState["completed"] = true;
                            dirty = true;
                        }
                        break;
                    }

                case "custom":
                    // Per schema: customEventKey names the EventBus key that completes the step.
                    {
                        var key = sd["customEventKey"]?.GetValue<string>();
                        if (string.IsNullOrEmpty(key)) break;
                        if (evt.Kind != key) break;
                        stepState["completed"] = true;
                        dirty = true;
                        break;
                    }
            }
        }

        if (dirty) qp.StepProgressJson = stateNode.ToJsonString();
        return dirty;
    }

    private static bool IsComplete(string stepProgressJson)
    {
        var state = JsonNode.Parse(stepProgressJson)?.AsObject();
        if (state is null || state.Count == 0) return false;
        foreach (var (_, node) in state)
        {
            var done = node?.AsObject()["completed"]?.GetValue<bool>() ?? false;
            if (!done) return false;
        }
        return true;
    }

    /// <summary>
    /// Evaluates a <c>stat</c>-step predicate against the observed value.
    /// Supports <c>between</c> (inclusive), <c>eq</c> (with float tolerance),
    /// <c>gte</c>, and <c>lte</c>. Returns <c>true</c> if any present
    /// comparator is satisfied — the first match in priority order wins,
    /// so an author who specifies both <c>between</c> and <c>gte</c> gets
    /// <c>between</c>'s semantics. Returns <c>false</c> if no comparators
    /// are present, which makes the step effectively unreachable; the
    /// schema should treat a missing comparator as an authoring error.
    /// </summary>
    private const double StatEqTolerance = 1e-9;

    private static bool EvaluateStatPredicate(JsonObject pred, double val)
    {
        // between: inclusive range. Authored as either [min, max] array or
        // { min, max } object — both shapes are common in JSON schemas, and
        // accepting either avoids surprising the author.
        var between = pred["between"];
        if (between is JsonArray arr && arr.Count == 2
            && arr[0] is JsonNode minNode && arr[1] is JsonNode maxNode
            && TryGetDouble(minNode, out var min) && TryGetDouble(maxNode, out var max))
        {
            return val >= min && val <= max;
        }
        if (between is JsonObject betweenObj
            && betweenObj["min"] is JsonNode minN && betweenObj["max"] is JsonNode maxN
            && TryGetDouble(minN, out var minV) && TryGetDouble(maxN, out var maxV))
        {
            return val >= minV && val <= maxV;
        }

        // eq: float-safe equality.
        if (pred["eq"] is JsonNode eqNode && TryGetDouble(eqNode, out var eq))
        {
            return Math.Abs(val - eq) <= StatEqTolerance;
        }

        // gte / lte: simple thresholds. Both can be present together to express
        // an open range (e.g. lte=10 + gte=5 acts like between=[5,10]).
        bool anyChecked = false;
        if (pred["gte"] is JsonNode gteNode && TryGetDouble(gteNode, out var gte))
        {
            if (val < gte) return false;
            anyChecked = true;
        }
        if (pred["lte"] is JsonNode lteNode && TryGetDouble(lteNode, out var lte))
        {
            if (val > lte) return false;
            anyChecked = true;
        }
        return anyChecked;
    }

    private static bool TryGetDouble(JsonNode node, out double v)
    {
        try
        {
            v = node.GetValue<double>();
            return true;
        }
        catch
        {
            v = 0;
            return false;
        }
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
    /// Reads a value as a string. Necessary because <c>System.Text.Json</c>
    /// deserializes <c>Dictionary&lt;string, object?&gt;</c> values as
    /// <see cref="JsonElement"/> rather than primitive types; calling
    /// <see cref="object.ToString"/> on a string <c>JsonElement</c> includes
    /// the surrounding quotes, which silently breaks equality comparisons.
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

/// <summary>
/// Helper used by the quest-start endpoint to build the initial
/// <c>StepProgressJson</c> from a QuestDefinition envelope. Pulled out as
/// a static helper so it can be unit tested without the evaluator.
/// </summary>
public static class QuestStarter
{
    /// <summary>
    /// Builds the initial step state JSON for a quest definition envelope.
    /// Accepts either the bare <c>data</c> subtree or a full envelope
    /// (<c>{ $schema, kind, data: {...} }</c>) — the latter is the shape
    /// stored in the DataFiles table.
    /// </summary>
    public static string Initialize(string envelopeOrDataJson)
    {
        var node = JsonNode.Parse(envelopeOrDataJson)?.AsObject();
        if (node is null) return new JsonObject().ToJsonString();
        // Detect envelope vs. bare data: envelopes have a "data" object.
        var def = node["data"] is JsonObject d ? d : node;
        var steps = def["steps"]?.AsArray();
        var state = new JsonObject();
        if (steps is null) return state.ToJsonString();
        foreach (var s in steps)
        {
            if (s is not JsonObject so) continue;
            var id = so["id"]?.GetValue<string>();
            if (string.IsNullOrEmpty(id)) continue;
            var type = so["type"]?.GetValue<string>() ?? "custom";
            var slot = new JsonObject { ["type"] = type, ["completed"] = false };
            // Accumulating step types need a running counter + target. The
            // "kill", "collect", "useSkill" canonical types from the schema
            // all count; "talkTo" and "reach" are one-shot. "eventCount" is
            // the legacy abstract type kept for back-compat.
            if (type == "kill" || type == "collect" || type == "useSkill" || type == "eventCount")
            {
                slot["count"] = 0;
                slot["target"] = so["count"]?.GetValue<int>() ?? 1;
            }
            state[id] = slot;
        }
        return state.ToJsonString();
    }
}
