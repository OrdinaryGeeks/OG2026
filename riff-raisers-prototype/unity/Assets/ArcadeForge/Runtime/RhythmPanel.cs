/*
 * RhythmPanel — Guitar-Hero-style note prompts that fire skills on completion.
 *
 * Open(skillEnv): spawns notes per the skill's xExtensions.rhythmPattern.
 *   "1-1-2-1"    → four notes 1 beat apart, lanes 1,1,2,1.
 *   "3-3-3-3-1"  → five notes, lanes per token.
 *   "hold-N"     → single sustained note (we approximate as one hit).
 *
 * On final note resolution: spend mana, apply skill.damage shape against
 * the entity list, drop loot for kills, emit zombieCured.
 *
 * The skill-resolution logic lives here (not in data/) because it reads
 * world positions. When porting to a more layered codebase, lift the
 * geometry helper into a SkillResolver class beside DamageResolver.
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcadeForge.Runtime
{
    public sealed class RhythmPanel : MonoBehaviour
    {
        const float BPM = 120f;
        const float SPB = 60f / BPM;
        const float LEAD_S = 2.0f;

        sealed class Note { public float Time; public int Lane; public string Hit; public RectTransform Tx; public Image Img; }

        // Refs given by Bootstrap.
        GameState _state;
        Transform _playerTx;
        List<SpawnedEntity> _entities;
        Canvas _canvas;
        HudController _hud;

        // UI.
        GameObject _panel;
        RectTransform _panelRect;
        RectTransform _hitLine;
        Text _header;
        Text _scoreText;

        // Active run.
        Dictionary<string, object> _skillEnv;
        List<Note> _notes;
        float _started;
        int _perfectStreak;
        int _hitsPerfect;
        int _hitsTotal;
        bool _done;
        int _lanes = 4;

        public bool IsOpen => _skillEnv != null;

        public void Init(GameState state, Canvas hudCanvas, HudController hud, Transform player, List<SpawnedEntity> entities)
        {
            _state = state;
            _canvas = hudCanvas;
            _hud = hud;
            _playerTx = player;
            _entities = entities;
            BuildUI();
            _panel.SetActive(false);
        }

        void BuildUI()
        {
            var hudData = EnvelopeRegistry.GetKind("HudDefinition")[0]?.Get("data").AsObj();
            var rt = hudData?.Get("xExtensions").AsObj()?.Get("rhythmTrack").AsObj();
            float W = 800, H = 120;
            string anchor = "bottomCenter";
            float ox = 0, oy = 140;
            if (rt != null)
            {
                var sz = rt.Get("size").AsObj();
                W = (float)sz.Get("width").AsNum();
                H = (float)sz.Get("height").AsNum();
                var off = rt.Get("offset").AsObj();
                ox = (float)off.Get("x").AsNum();
                oy = (float)off.Get("y").AsNum();
                anchor = rt.Get("anchor").AsStr() ?? anchor;
                var cfg = rt.Get("config").AsObj();
                _lanes = (int)(cfg?.Get("lanes")?.AsNum() ?? 4);
            }

            // Place at bottom-center.
            _panel = new GameObject("RhythmPanel", typeof(RectTransform));
            _panel.transform.SetParent(_canvas.transform, false);
            _panelRect = _panel.GetComponent<RectTransform>();
            _panelRect.anchorMin = _panelRect.anchorMax = new Vector2(0.5f, 0f);
            _panelRect.pivot = new Vector2(0.5f, 0f);
            _panelRect.anchoredPosition = new Vector2(ox, oy);
            _panelRect.sizeDelta = new Vector2(W, H);
            _panel.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.92f);

            // Lane separators.
            float laneW = W / _lanes;
            for (int i = 1; i < _lanes; i++)
            {
                var sep = NewChild("Lane" + i, _panel.transform, new Vector2(laneW * i - W / 2, 0), new Vector2(1, H), new Vector2(0.5f, 0.5f));
                sep.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f);
            }

            // Hit line near bottom.
            var hl = NewChild("HitLine", _panel.transform, new Vector2(0, 20 - H / 2), new Vector2(W - 6, 3), new Vector2(0.5f, 0.5f));
            hl.AddComponent<Image>().color = new Color(1f, 0.78f, 0.28f);
            _hitLine = hl.GetComponent<RectTransform>();

            // Header text.
            var hdr = NewChild("Header", _panel.transform, new Vector2(0, H / 2 - 12), new Vector2(W - 16, 20), new Vector2(0.5f, 0.5f));
            _header = hdr.AddComponent<Text>();
            _header.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _header.fontSize = 14;
            _header.alignment = TextAnchor.MiddleLeft;
            _header.color = Color.white;

            // Score text.
            var scr = NewChild("Score", _panel.transform, new Vector2(0, H / 2 - 32), new Vector2(W - 16, 18), new Vector2(0.5f, 0.5f));
            _scoreText = scr.AddComponent<Text>();
            _scoreText.font = _header.font;
            _scoreText.fontSize = 12;
            _scoreText.alignment = TextAnchor.MiddleRight;
            _scoreText.color = new Color(0.85f, 0.85f, 0.85f);
        }

        GameObject NewChild(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        public void Open(Dictionary<string, object> skillEnv)
        {
            _skillEnv = skillEnv;
            _started = Time.time;
            _perfectStreak = 0;
            _hitsPerfect = 0;
            _hitsTotal = 0;
            _done = false;

            // Clear previous notes.
            if (_notes != null) foreach (var n in _notes) if (n.Tx != null) Destroy(n.Tx.gameObject);
            _notes = new List<Note>();

            // Parse pattern.
            string pattern = skillEnv.Get("data").AsObj().Get("xExtensions").AsObj()?.Get("rhythmPattern").AsStr();
            var notes = ParsePattern(pattern);

            // Spawn UI elements.
            float W = _panelRect.sizeDelta.x;
            float H = _panelRect.sizeDelta.y;
            float laneW = W / _lanes;
            foreach (var (time, lane) in notes)
            {
                var n = new Note { Time = time, Lane = lane };
                var go = NewChild($"Note_{time:F2}_{lane}", _panel.transform,
                    new Vector2(0, 0), new Vector2(28, 28), new Vector2(0.5f, 0.5f));
                n.Tx = go.GetComponent<RectTransform>();
                n.Img = go.AddComponent<Image>();
                n.Img.color = new Color(0.24f, 0.55f, 0.88f);
                _notes.Add(n);
            }

            _header.text = $"{skillEnv.Get("data").AsObj().Get("displayName").AsStr()} — Space / LMB on the beat";
            _panel.SetActive(true);
        }

        static List<(float time, int lane)> ParsePattern(string pattern)
        {
            var list = new List<(float, int)>();
            if (string.IsNullOrEmpty(pattern)) { list.Add((LEAD_S, 1)); return list; }
            if (pattern.StartsWith("hold-"))
            {
                list.Add((LEAD_S, 1));
                return list;
            }
            var tokens = pattern.Split('-');
            for (int i = 0; i < tokens.Length; i++)
            {
                if (!int.TryParse(tokens[i], out int lane)) continue;
                list.Add((LEAD_S + i * SPB, lane));
            }
            return list;
        }

        public void TryHit()
        {
            if (!IsOpen) return;
            float t = Time.time - _started;
            Note best = null; float bestDt = float.PositiveInfinity;
            foreach (var n in _notes)
            {
                if (n.Hit != null) continue;
                float dt = Mathf.Abs(t - n.Time);
                if (dt < bestDt) { bestDt = dt; best = n; }
            }
            if (best == null || bestDt > 0.15f) { AudioEngine.I.NoteHit("Miss"); _perfectStreak = 0; return; }
            string q = bestDt < 0.05f ? "Perfect" : "Good";
            best.Hit = q;
            _hitsTotal++;
            if (q == "Perfect")
            {
                _hitsPerfect++;
                _perfectStreak++;
                if (_perfectStreak == 5)
                {
                    EventBus.Emit("streak5", new Dictionary<string, object> { ["skillId"] = _skillEnv.Get("id").AsStr() });
                    AudioEngine.I.Streak();
                }
            }
            else _perfectStreak = 0;
            AudioEngine.I.NoteHit(q);
        }

        void Update()
        {
            if (!IsOpen) return;
            float t = Time.time - _started;

            // Auto-miss past windows.
            foreach (var n in _notes)
                if (n.Hit == null && t > n.Time + 0.15f) { n.Hit = "Miss"; _perfectStreak = 0; }

            // Position notes.
            float W = _panelRect.sizeDelta.x;
            float H = _panelRect.sizeDelta.y;
            float laneW = W / _lanes;
            float hitY = 20 - H / 2;
            float fallPxPerSec = Mathf.Max(20f, (H - 30) / LEAD_S);
            foreach (var n in _notes)
            {
                float y = hitY + (n.Time - t) * fallPxPerSec;
                int laneIdx = Mathf.Clamp(n.Lane - 1, 0, _lanes - 1);
                float x = laneW * (laneIdx + 0.5f) - W / 2;
                n.Tx.anchoredPosition = new Vector2(x, y);
                n.Img.color = n.Hit == "Perfect" ? new Color(0.49f, 0.99f, 0.49f)
                            : n.Hit == "Good"    ? new Color(1f, 0.82f, 0.38f)
                            : n.Hit == "Miss"    ? new Color(0.53f, 0.53f, 0.53f)
                                                 : new Color(0.24f, 0.55f, 0.88f);
            }

            _scoreText.text = $"Perfect: {_hitsPerfect}  Streak: {_perfectStreak}";

            // End condition.
            float lastTime = 0;
            foreach (var n in _notes) if (n.Time > lastTime) lastTime = n.Time;
            if (!_done && t > lastTime + 0.25f)
            {
                _done = true;
                FireSkill();
                Close();
            }
        }

        void Close()
        {
            _skillEnv = null;
            _panel.SetActive(false);
        }

        void FireSkill()
        {
            var data = _skillEnv.Get("data").AsObj();
            var cost = data.Get("cost").AsObj();
            if (cost != null)
            {
                float amt = (float)cost.Get("amount").AsNum();
                _state.Mana = Mathf.Max(0, _state.Mana - amt);
            }
            string track = data.Get("xExtensions").AsObj()?.Get("track").AsStr();
            AudioEngine.I.SkillFire(track);

            var dmg = data.Get("damage").AsObj();
            if (dmg != null) ResolveDamage(dmg);

            var shield = data.Get("shielding").AsObj();
            if (shield != null)
            {
                float absorb = (float)shield.Get("absorbAmount").AsNum();
                float dur = (float)(shield.Get("duration")?.AsNum() ?? 5);
                _state.Absorb = Mathf.Max(_state.Absorb, absorb);
                _state.AbsorbUntil = _state.GameTime + dur;
            }
        }

        void ResolveDamage(Dictionary<string, object> dmg)
        {
            string shape = dmg.Get("shape").AsStr();
            var shapeParams = dmg.Get("shapeParams").AsObj();
            float perfectRatio = _hitsTotal > 0 ? (float)_hitsPerfect / _hitsTotal : 0;
            float mult = 1f + perfectRatio * 0.5f;

            Vector2 pp = WorldBuilder.WorldToTile(_playerTx.position);
            Vector2 facing = _state.PlayerFacing;

            foreach (var ent in _entities)
            {
                if (!ent.Alive) continue;
                if (ent.Faction != "hostile") continue;
                Vector2 ep = WorldBuilder.WorldToTile(ent.Tx.position);
                Vector2 d = ep - pp;
                bool hit = false;
                if (shape == "area")
                {
                    float r = (float)(shapeParams?.Get("radius")?.AsNum() ?? 1);
                    hit = d.sqrMagnitude <= r * r;
                }
                else if (shape == "linear")
                {
                    float length = (float)(shapeParams?.Get("length")?.AsNum() ?? 1);
                    float width = (float)(shapeParams?.Get("width")?.AsNum() ?? 1) * 0.5f;
                    float along = d.x * facing.x + d.y * facing.y;
                    float perp = Mathf.Abs(-d.x * facing.y + d.y * facing.x);
                    hit = along >= 0 && along <= length && perp <= width;
                }
                else if (shape == "single")
                {
                    hit = d.sqrMagnitude <= 1f;
                }
                if (!hit) continue;

                int baseDmg = DamageResolver.Resolve(_skillEnv, ent.ArmorTypeId);
                int dealt = Mathf.RoundToInt(baseDmg * mult);
                ent.Hp -= dealt;
                ent.FlashUntil = _state.GameTime + 0.25f;
                if (ent.Hp <= 0)
                {
                    ent.Alive = false;
                    ent.Tx.gameObject.SetActive(false);
                    AudioEngine.I.Cure();
                    EventBus.Emit("zombieCured", new Dictionary<string, object>
                    {
                        ["entityId"] = ent.DefId,
                        ["trackUsed"] = _skillEnv.Get("data").AsObj().Get("xExtensions").AsObj()?.Get("track").AsStr(),
                        ["perfectCount"] = (long)_hitsPerfect
                    });
                    var defLoot = EnvelopeRegistry.Data(ent.DefId)?.Get("lootTableId").AsStr();
                    if (!string.IsNullOrEmpty(defLoot))
                    {
                        var drops = LootRoller.Roll(defLoot, _state);
                        foreach (var dp in drops)
                            _state.Inventory[dp.ItemRef] = _state.Inventory.GetValueOrDefault(dp.ItemRef) + dp.Qty;
                    }
                }
            }
        }
    }
}
