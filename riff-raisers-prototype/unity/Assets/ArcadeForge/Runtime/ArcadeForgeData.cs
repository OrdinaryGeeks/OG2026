/*
 * ArcadeForge — Data Layer (no UnityEngine.GameObject / MonoBehaviour /
 * Canvas / Input dependencies allowed in this file).
 *
 * Mirrors the JS prototype's data/ split. Every class here is a static
 * helper or POCO so the same shapes survive the Unity → ScriptableObject
 * migration later: replace `Dictionary<string, object>` with typed SOs and
 * you keep the same call sites.
 *
 * Contents:
 *   EnvelopeRegistry    — load + index envelopes by id and kind
 *   EventBus            — pub/sub
 *   ConditionEvaluator  — string-predicate evaluation
 *   QuestEvaluator      — drives QuestDefinition.steps from events
 *   LootRoller          — weighted rolls against LootTable
 *   RandomRangeRoller   — gaussian/uniform sampling
 *   DamageResolver      — damage × armor matrix
 *   GameState           — POCO snapshot of the running session
 *   ProgressStore       — JSON I/O against Application.persistentDataPath
 */
using System;
using System.Collections.Generic;
using System.IO;

namespace ArcadeForge.Runtime
{
    // -------------------------------------------------------------------- //
    //                              Registry                                //
    // -------------------------------------------------------------------- //
    public static class EnvelopeRegistry
    {
        static readonly Dictionary<string, Dictionary<string, object>> _byId = new();
        static readonly Dictionary<string, List<Dictionary<string, object>>> _byKind = new();

        /// <summary>Hook for surfacing dangling-ref warnings to the view layer.</summary>
        public static Action<string> OnWarn;

        public static void Load(IEnumerable<Dictionary<string, object>> envelopes)
        {
            _byId.Clear();
            _byKind.Clear();
            foreach (var env in envelopes)
            {
                if (env == null) continue;
                var id = env.Get("id").AsStr();
                var kind = env.Get("kind").AsStr();
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(kind)) continue;
                if (_byId.ContainsKey(id)) { Warn($"duplicate id {id}"); continue; }
                _byId[id] = env;
                if (!_byKind.TryGetValue(kind, out var list)) { list = new(); _byKind[kind] = list; }
                list.Add(env);
            }
        }

        public static void LoadFromJson(string json)
        {
            var arr = MiniJson.Deserialize(json) as List<object>;
            if (arr == null) { Warn("envelope JSON did not parse as array"); return; }
            var typed = new List<Dictionary<string, object>>();
            foreach (var o in arr) if (o is Dictionary<string, object> d) typed.Add(d);
            Load(typed);
        }

        public static Dictionary<string, object> Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_byId.TryGetValue(id, out var env)) return env;
            Warn($"dangling ref: {id}");
            return null;
        }

        public static List<Dictionary<string, object>> GetKind(string kind)
        {
            if (_byKind.TryGetValue(kind, out var list)) return list;
            return new List<Dictionary<string, object>>();
        }

        public static Dictionary<string, object> Data(string id)
        {
            var env = Get(id);
            return env?.Get("data").AsObj();
        }

        static void Warn(string msg)
        {
            UnityEngine.Debug.LogWarning($"[EnvelopeRegistry] {msg}");
            OnWarn?.Invoke(msg);
        }
    }

    // -------------------------------------------------------------------- //
    //                              EventBus                                //
    // -------------------------------------------------------------------- //
    public static class EventBus
    {
        static readonly Dictionary<string, List<Action<Dictionary<string, object>>>> _listeners = new();

        public static void Clear() => _listeners.Clear();

        public static void On(string kind, Action<Dictionary<string, object>> handler)
        {
            if (!_listeners.TryGetValue(kind, out var list)) { list = new(); _listeners[kind] = list; }
            list.Add(handler);
        }

        public static void Emit(string kind, Dictionary<string, object> payload = null)
        {
            if (!_listeners.TryGetValue(kind, out var list)) return;
            // Snapshot so handlers can subscribe/emit recursively.
            var copy = list.ToArray();
            foreach (var fn in copy)
            {
                try { fn(payload ?? new Dictionary<string, object>()); }
                catch (Exception e) { UnityEngine.Debug.LogException(e); }
            }
        }
    }

    // -------------------------------------------------------------------- //
    //                         ConditionEvaluator                           //
    // -------------------------------------------------------------------- //
    public static class ConditionEvaluator
    {
        public static bool Evaluate(string condStr, GameState state)
        {
            if (string.IsNullOrEmpty(condStr)) return true;
            int idx = condStr.IndexOf(':');
            string head = idx < 0 ? condStr : condStr.Substring(0, idx);
            string arg  = idx < 0 ? ""      : condStr.Substring(idx + 1);
            switch (head)
            {
                case "questActive":
                case "hasQuest":
                    return state.ActiveQuests.ContainsKey(arg);
                case "questCompleted":
                    return state.CompletedQuests.Contains(arg);
                default:
                    UnityEngine.Debug.LogWarning($"[ConditionEvaluator] unknown predicate '{condStr}'");
                    return false;
            }
        }
    }

    // -------------------------------------------------------------------- //
    //                         RandomRangeRoller                            //
    // -------------------------------------------------------------------- //
    public static class RandomRangeRoller
    {
        static readonly System.Random _rng = new();

        public static int Roll(string rangeId)
        {
            var d = EnvelopeRegistry.Data(rangeId);
            if (d == null) return 0;
            double min = d.Get("min").AsNum();
            double max = d.Get("max").AsNum();
            string dist = d.Get("distribution").AsStr() ?? "uniform";
            if (dist == "gaussian")
            {
                double sigma = d.Get("gaussianSigma").AsNum();
                if (sigma <= 0) sigma = 1;
                double u1 = 1.0 - _rng.NextDouble();
                double u2 = 1.0 - _rng.NextDouble();
                double z = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
                double mean = (min + max) * 0.5;
                double v = mean + z * sigma;
                if (v < min) v = min; else if (v > max) v = max;
                return (int)Math.Round(v);
            }
            return (int)Math.Round(min + _rng.NextDouble() * (max - min));
        }
    }

    // -------------------------------------------------------------------- //
    //                          DamageResolver                              //
    // -------------------------------------------------------------------- //
    public static class DamageResolver
    {
        public static double Multiplier(string damageTypeId, string armorTypeId)
        {
            var d = EnvelopeRegistry.Data(damageTypeId);
            if (d == null) return 1.0;
            var matrix = d.Get("matrix").AsObj();
            if (matrix == null || string.IsNullOrEmpty(armorTypeId)) return 1.0;
            if (matrix.TryGetValue(armorTypeId, out var m)) return m.AsNum();
            return 1.0;
        }

        public static int Resolve(Dictionary<string, object> skillEnv, string targetArmorTypeId)
        {
            var dmg = skillEnv?.Get("data").AsObj()?.Get("damage").AsObj();
            if (dmg == null) return 0;
            var amount = dmg.Get("amount").AsNum();
            var dtId = dmg.Get("damageTypeId").AsStr();
            return (int)Math.Round(amount * Multiplier(dtId, targetArmorTypeId));
        }
    }

    // -------------------------------------------------------------------- //
    //                            LootRoller                                //
    // -------------------------------------------------------------------- //
    public sealed class LootDrop { public string ItemRef; public int Qty; }

    public static class LootRoller
    {
        static readonly System.Random _rng = new();

        public static List<LootDrop> Roll(string tableId, GameState state)
        {
            var d = EnvelopeRegistry.Data(tableId);
            var drops = new List<LootDrop>();
            if (d == null) return drops;

            var rolls = d.Get("rolls").AsObj();
            int min = rolls != null ? (int)rolls.Get("min").AsNum() : 1;
            int max = rolls != null ? (int)rolls.Get("max").AsNum() : 1;
            int rollCount = _rng.Next(min, max + 1);

            var entries = d.Get("entries").AsArr();
            if (entries == null) return drops;

            for (int i = 0; i < rollCount; i++)
            {
                var eligible = new List<Dictionary<string, object>>();
                double total = 0;
                foreach (var raw in entries)
                {
                    var e = raw as Dictionary<string, object>;
                    if (e == null) continue;
                    var conds = e.Get("conditions").AsArr();
                    bool ok = true;
                    if (conds != null)
                        foreach (var c in conds)
                            if (!ConditionEvaluator.Evaluate(c.AsStr(), state)) { ok = false; break; }
                    if (!ok) continue;
                    eligible.Add(e);
                    total += e.Get("weight").AsNum();
                }
                if (total <= 0) continue;

                double r = _rng.NextDouble() * total;
                foreach (var e in eligible)
                {
                    r -= e.Get("weight").AsNum();
                    if (r <= 0)
                    {
                        int minQ = (int)(e.Get("minQty")?.AsNum() ?? 1);
                        int maxQ = (int)(e.Get("maxQty")?.AsNum() ?? 1);
                        int qty = _rng.Next(minQ, maxQ + 1);
                        drops.Add(new LootDrop { ItemRef = e.Get("itemRef").AsStr(), Qty = qty });
                        break;
                    }
                }
            }
            return drops;
        }
    }

    // -------------------------------------------------------------------- //
    //                          QuestEvaluator                              //
    // -------------------------------------------------------------------- //
    /// <summary>
    /// Walks QuestDefinition.steps in response to events.
    /// Step types → event keys:
    ///   talkTo  → dialogueClosed (payload.entityId)
    ///   kill    → zombieCured    (payload.entityId)
    ///   reach   → poiEntered     (payload.poiId)
    /// </summary>
    public static class QuestEvaluator
    {
        public static void Init(GameState state)
        {
            EventBus.On("questAccepted", p => Accept(state, p.Get("questId").AsStr()));
            EventBus.On("dialogueClosed", p => TickByType(state, "talkTo", p.Get("entityId").AsStr()));
            EventBus.On("zombieCured",    p => TickByType(state, "kill",   p.Get("entityId").AsStr()));
            EventBus.On("poiEntered",     p => TickByType(state, "reach",  p.Get("poiId").AsStr()));
        }

        static void Accept(GameState state, string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;
            if (state.ActiveQuests.ContainsKey(questId)) return;
            if (state.CompletedQuests.Contains(questId)) return;
            var def = EnvelopeRegistry.Data(questId);
            if (def == null) return;
            var steps = def.Get("steps").AsArr();
            if (steps == null || steps.Count == 0) return;
            var first = steps[0] as Dictionary<string, object>;
            var prog = new QuestProgress();
            prog.CurrentStepIds.Add(first.Get("id").AsStr());
            prog.StepCounts[first.Get("id").AsStr()] = 0;
            state.ActiveQuests[questId] = prog;
            EventBus.Emit("questUpdated", new Dictionary<string, object> { ["questId"] = questId });
        }

        static void TickByType(GameState state, string type, string targetId)
        {
            if (string.IsNullOrEmpty(targetId)) return;
            // Snapshot the keys; advance may mutate.
            var questIds = new List<string>(state.ActiveQuests.Keys);
            foreach (var qid in questIds)
            {
                if (!state.ActiveQuests.TryGetValue(qid, out var prog)) continue;
                var def = EnvelopeRegistry.Data(qid);
                if (def == null) continue;
                var steps = def.Get("steps").AsArr();
                var current = new List<string>(prog.CurrentStepIds);
                foreach (var sid in current)
                {
                    var step = FindStep(steps, sid);
                    if (step == null) continue;
                    if (step.Get("type").AsStr() != type) continue;
                    if (step.Get("targetId").AsStr() != targetId) continue;
                    int needed = (int)(step.Get("count")?.AsNum() ?? 1);
                    prog.StepCounts[sid] = prog.StepCounts.GetValueOrDefault(sid) + 1;
                    if (prog.StepCounts[sid] >= needed) AdvanceStep(state, qid, sid);
                    EventBus.Emit("questUpdated", new Dictionary<string, object> { ["questId"] = qid });
                }
            }
        }

        static Dictionary<string, object> FindStep(List<object> steps, string sid)
        {
            if (steps == null) return null;
            foreach (var raw in steps)
            {
                var s = raw as Dictionary<string, object>;
                if (s != null && s.Get("id").AsStr() == sid) return s;
            }
            return null;
        }

        static void AdvanceStep(GameState state, string questId, string stepId)
        {
            var def = EnvelopeRegistry.Data(questId);
            var prog = state.ActiveQuests[questId];
            var step = FindStep(def.Get("steps").AsArr(), stepId);
            prog.CurrentStepIds.Remove(stepId);
            var nexts = step.Get("nextStepIds").AsArr();
            if (nexts == null || nexts.Count == 0) { Complete(state, questId); return; }
            foreach (var n in nexts)
            {
                var nid = n.AsStr();
                prog.CurrentStepIds.Add(nid);
                prog.StepCounts[nid] = 0;
            }
        }

        static void Complete(GameState state, string questId)
        {
            var def = EnvelopeRegistry.Data(questId);
            state.ActiveQuests.Remove(questId);
            state.CompletedQuests.Add(questId);
            var lootId = def.Get("rewardLootTableId").AsStr();
            var drops = !string.IsNullOrEmpty(lootId) ? LootRoller.Roll(lootId, state) : new List<LootDrop>();
            foreach (var d in drops)
            {
                state.Inventory[d.ItemRef] = state.Inventory.GetValueOrDefault(d.ItemRef) + d.Qty;
            }
            state.Xp += (int)(def.Get("rewardXp")?.AsNum() ?? 0);
            var bonuses = def.Get("rewardBonusIds").AsArr();
            if (bonuses != null) foreach (var b in bonuses) BonusApplier.Apply(state, b.AsStr());

            var payload = new Dictionary<string, object>
            {
                ["questId"] = questId,
                ["drops"] = drops
            };
            EventBus.Emit("questCompleted", payload);
        }
    }

    public sealed class QuestProgress
    {
        public List<string> CurrentStepIds = new();
        public Dictionary<string, int> StepCounts = new();
    }

    // -------------------------------------------------------------------- //
    //                          BonusApplier                                //
    // -------------------------------------------------------------------- //
    public static class BonusApplier
    {
        public static void Apply(GameState state, string bonusId)
        {
            if (string.IsNullOrEmpty(bonusId)) return;
            var d = EnvelopeRegistry.Data(bonusId);
            if (d == null) return;
            double duration = d.Get("duration").AsNum();
            float expires = duration > 0 ? (float)(state.GameTime + duration) : float.PositiveInfinity;
            state.Buffs.Add(new ActiveBuff { BonusId = bonusId, ExpiresAt = expires, Effects = d.Get("effects").AsArr() });
            EventBus.Emit("bonusApplied", new Dictionary<string, object> { ["bonusId"] = bonusId });
        }
    }

    public sealed class ActiveBuff
    {
        public string BonusId;
        public float ExpiresAt;
        public List<object> Effects;
    }

    // -------------------------------------------------------------------- //
    //                              GameState                               //
    // -------------------------------------------------------------------- //
    public sealed class GameState
    {
        public float GameTime;

        // Player.
        public UnityEngine.Vector2 PlayerPos = new UnityEngine.Vector2(0.5f, 1.5f);
        public UnityEngine.Vector2 PlayerFacing = UnityEngine.Vector2.right;
        public float Hp;
        public float Mana;
        public float HpMax;
        public float ManaMax;
        public float HpRegen;
        public float ManaRegen;
        public int Xp;
        public int Level = 1;
        public float SpeedMult = 1f;
        public float Absorb;
        public float AbsorbUntil;

        // Cooldowns: skillId → seconds remaining.
        public Dictionary<string, float> Cooldowns = new();

        // Quest + inventory.
        public Dictionary<string, QuestProgress> ActiveQuests = new();
        public HashSet<string> CompletedQuests = new();
        public HashSet<string> CompletedChapters = new();
        public Dictionary<string, int> Inventory = new();
        public Dictionary<string, int> ChallengeCounters = new();
        public List<ActiveBuff> Buffs = new();

        // Refs into the registry kept by id only — view layer resolves.
        public string ChapterId;
        public string CampaignId;
        public string MapId;
        public string HudId;

        // Active hotbar — three slots of skillId (null = empty).
        public string[] Hotbar = new string[4];

        // POIs already fired (one-shot trigger memo).
        public HashSet<string> FiredPois = new();
    }

    // -------------------------------------------------------------------- //
    //                           ProgressStore                              //
    // -------------------------------------------------------------------- //
    /// <summary>JSON-on-disk, written to Application.persistentDataPath.</summary>
    public static class ProgressStore
    {
        const string FILE = "riff-raisers.progress.v1.json";

        static string Path => System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, FILE);

        public static Dictionary<string, object> Load()
        {
            try
            {
                if (!File.Exists(Path)) return null;
                return MiniJson.Deserialize(File.ReadAllText(Path)) as Dictionary<string, object>;
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning($"[ProgressStore] load failed: {e.Message}"); return null; }
        }

        public static void Save(GameState state)
        {
            try
            {
                var snap = new Dictionary<string, object>
                {
                    ["completedQuests"] = new List<object>(System.Linq.Enumerable.Cast<object>(state.CompletedQuests)),
                    ["completedChapters"] = new List<object>(System.Linq.Enumerable.Cast<object>(state.CompletedChapters)),
                    ["inventory"] = ToDictObj(state.Inventory),
                    ["xp"] = (long)state.Xp,
                    ["challengeCounters"] = ToDictObj(state.ChallengeCounters)
                };
                File.WriteAllText(Path, MiniJson.Serialize(snap));
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning($"[ProgressStore] save failed: {e.Message}"); }
        }

        public static void Clear()
        {
            try { if (File.Exists(Path)) File.Delete(Path); } catch { /* ignore */ }
        }

        static Dictionary<string, object> ToDictObj(Dictionary<string, int> d)
        {
            var o = new Dictionary<string, object>();
            foreach (var kv in d) o[kv.Key] = (long)kv.Value;
            return o;
        }
    }
}
