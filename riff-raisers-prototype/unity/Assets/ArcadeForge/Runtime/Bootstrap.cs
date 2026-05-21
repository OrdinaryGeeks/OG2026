/*
 * Bootstrap — Riff Raisers main coordinator.
 *
 * Lifecycle:
 *   Awake:
 *     - load envelope JSON from Resources
 *     - parse + index via EnvelopeRegistry
 *     - build InputBindings from InputProfile envelope
 *     - construct GameState from ClassDefinition baseStats
 *   Start:
 *     - WorldBuilder builds tiles / entities / buildings
 *     - spawn the player object
 *     - create HUD canvas, RhythmPanel, DialogueOverlay
 *     - wire EventBus listeners
 *     - QuestEvaluator.Init
 *     - restore progress from disk
 *     - show intro card from chapter narrativeText
 *   Update:
 *     - tick gameTime / regen / cooldowns
 *     - if rhythm panel open → route input to it, skip world tick
 *     - if dialogue open → skip world tick
 *     - else: move player, run enemy AI, check POI triggers
 *
 * Anything that touches Transforms or UI is in this file or its peers.
 * The data-layer files never reference UnityEngine.GameObject so they
 * port cleanly to a ScriptableObject-driven world later.
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcadeForge.Runtime
{
    public sealed class Bootstrap : MonoBehaviour
    {
        [Tooltip("Resources path (without extension). Loads as a TextAsset.")]
        public string EnvelopesResource = "RiffRaisersEnvelopes";

        // Runtime refs.
        GameState _state;
        List<SpawnedEntity> _entities;
        Transform _playerTx;
        Camera _camera;

        HudController _hud;
        RhythmPanel _rhythm;
        DialogueOverlay _dialogue;

        GameObject _introCard;
        Text _introTitle, _introBody;
        GameObject _endCard;
        Text _endBody;
        Text _warnText;

        bool _playing;
        bool _endedCard;

        void Awake()
        {
            // Wire up the warning surface BEFORE loading envelopes so dangling
            // refs from the very first parse show up in-canvas.
            EnvelopeRegistry.OnWarn = ShowWarn;
            EventBus.Clear();

            var ta = Resources.Load<TextAsset>(EnvelopesResource);
            if (ta == null) { Debug.LogError($"[Bootstrap] Missing Resources/{EnvelopesResource}.json"); enabled = false; return; }
            EnvelopeRegistry.LoadFromJson(ta.text);

            var inputProfile = EnvelopeRegistry.GetKind("InputProfile");
            if (inputProfile.Count == 0) { Debug.LogError("[Bootstrap] No InputProfile envelope loaded."); enabled = false; return; }
            InputBindings.Build(inputProfile[0]);

            BuildGameState();
        }

        void Start()
        {
            // World.
            _entities = new List<SpawnedEntity>();
            var placement = FindPlacementForMap(_state.MapId);
            WorldBuilder.BuildScene(_state.MapId, placement, _entities);

            // Player.
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Player";
            go.transform.localScale = new Vector3(0.5f, 0.6f, 0.5f);
            go.transform.position = WorldBuilder.TileToWorld(_state.PlayerPos.x, _state.PlayerPos.y, 0.5f);
            Destroy(go.GetComponent<Collider>());
            ShaderKit.Tint(go, new Color(1f, 0.78f, 0.28f));
            _playerTx = go.transform;
            // Facing indicator child (a small cube poking forward).
            var arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arrow.name = "Facing";
            arrow.transform.SetParent(_playerTx, false);
            arrow.transform.localScale = new Vector3(0.15f, 0.15f, 0.7f);
            arrow.transform.localPosition = new Vector3(0, 0, 0.7f);
            Destroy(arrow.GetComponent<Collider>());
            ShaderKit.Tint(arrow, Color.white);

            // Camera setup — top-down ortho looking at the play area.
            _camera = Camera.main ?? new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            _camera.tag = "MainCamera";
            _camera.transform.position = new Vector3(2f * WorldBuilder.TileSize, 12, 2f * WorldBuilder.TileSize);
            _camera.transform.rotation = Quaternion.Euler(75f, 0f, 0f);
            _camera.orthographic = true;
            _camera.orthographicSize = 4.5f;
            _camera.backgroundColor = new Color(0.05f, 0.05f, 0.05f);
            _camera.clearFlags = CameraClearFlags.SolidColor;

            // HUD + overlays.
            _hud = gameObject.AddComponent<HudController>();
            _hud.Init(_state, EnvelopeRegistry.GetKind("HudDefinition")[0]);

            _rhythm = gameObject.AddComponent<RhythmPanel>();
            _rhythm.Init(_state, _hud.Canvas, _hud, _playerTx, _entities);

            _dialogue = gameObject.AddComponent<DialogueOverlay>();
            _dialogue.Init(_hud.Canvas);

            // Audio.
            gameObject.AddComponent<AudioEngine>();

            // Intro + end cards.
            BuildIntroAndEndCards();
            BuildWarningStrip();

            // QuestEvaluator hooks up to EventBus.
            QuestEvaluator.Init(_state);

            // Wire game-specific listeners.
            EventBus.On("bonusApplied", p =>
            {
                var env = EnvelopeRegistry.Data(p.Get("bonusId").AsStr());
                if (env == null) return;
                var effects = env.Get("effects").AsArr();
                if (effects == null) return;
                foreach (var raw in effects)
                {
                    var e = raw as Dictionary<string, object>;
                    if (e == null) continue;
                    if (e.Get("kind").AsStr() == "speedBonus")
                    {
                        bool pct = e.Get("isPercent").AsBool();
                        float amt = (float)e.Get("amount").AsNum();
                        _state.SpeedMult = 1f + (pct ? amt : amt);
                    }
                }
            });
            EventBus.On("streak5", _ => BonusApplier.Apply(_state, "riff-raisers:bonus-groove-streak"));
            EventBus.On("zombieCured", _ =>
            {
                const string CID = "riff-raisers:challenge-cure-100-zombies";
                _state.ChallengeCounters[CID] = _state.ChallengeCounters.GetValueOrDefault(CID) + 1;
            });
            EventBus.On("questCompleted", p =>
            {
                if (p.Get("questId").AsStr() != "riff-raisers:quest-revive-the-band") return;
                _state.CompletedChapters.Add($"{_state.CampaignId}:{_state.ChapterId}");
                ProgressStore.Save(_state);
                var drops = p.Get("drops") as List<LootDrop> ?? new List<LootDrop>();
                ShowEndCard(drops);
            });

            // Restore prior progress (challenge counter etc.).
            var saved = ProgressStore.Load();
            if (saved != null)
            {
                var inv = saved.Get("inventory").AsObj();
                if (inv != null) foreach (var kv in inv) _state.Inventory[kv.Key] = (int)kv.Value.AsNum();
                var ch = saved.Get("challengeCounters").AsObj();
                if (ch != null) foreach (var kv in ch) _state.ChallengeCounters[kv.Key] = (int)kv.Value.AsNum();
            }

            // Show intro.
            var chapter = EnvelopeRegistry.GetKind("CampaignDefinition")[0]
                ?.Get("data").AsObj()?.Get("chapters").AsArr()[0] as Dictionary<string, object>;
            _introTitle.text = chapter?.Get("title").AsStr() ?? "Chapter";
            _introBody.text = chapter?.Get("narrativeText").AsStr() ?? "";
            _introCard.SetActive(true);
        }

        void BuildGameState()
        {
            var cls = EnvelopeRegistry.Data("riff-raisers:class-riffmancer");
            var hpStat = EnvelopeRegistry.Data("riff-raisers:stat-hp");
            var manaStat = EnvelopeRegistry.Data("riff-raisers:stat-mana");

            var campaign = EnvelopeRegistry.GetKind("CampaignDefinition")[0];
            var chapter = campaign.Get("data").AsObj().Get("chapters").AsArr()[0] as Dictionary<string, object>;

            _state = new GameState
            {
                Hp = (float)(cls.Get("baseStats").AsObj().Get("riff-raisers:stat-hp")?.AsNum() ?? hpStat.Get("default").AsNum()),
                HpMax = (float)hpStat.Get("max").AsNum(),
                HpRegen = (float)hpStat.Get("regenPerSec").AsNum(),
                Mana = (float)(cls.Get("baseStats").AsObj().Get("riff-raisers:stat-mana")?.AsNum() ?? manaStat.Get("default").AsNum()),
                ManaMax = (float)manaStat.Get("max").AsNum(),
                ManaRegen = (float)manaStat.Get("regenPerSec").AsNum(),
                ChapterId = chapter.Get("id").AsStr(),
                CampaignId = campaign.Get("id").AsStr(),
                MapId = chapter.Get("mapId").AsStr(),
                HudId = EnvelopeRegistry.GetKind("HudDefinition")[0].Get("id").AsStr()
            };

            // Hotbar — class envelope grants Power Chord at L1, Arpeggio at L3,
            // Feedback Shield at L5. For the prototype we surface all three at
            // L1 so the demo loop is exercisable. AMBIGUITY: matches the JS
            // prototype's compromise; revert once a level-up loop exists.
            var granted = cls.Get("grantedSkills").AsArr();
            for (int i = 0; i < granted.Count && i < 3; i++)
            {
                var g = granted[i] as Dictionary<string, object>;
                _state.Hotbar[i] = g.Get("skillId").AsStr();
            }
        }

        string FindPlacementForMap(string mapId)
        {
            foreach (var p in EnvelopeRegistry.GetKind("PlacementDefinition"))
                if (p.Get("data").AsObj().Get("mapId").AsStr() == mapId)
                    return p.Get("id").AsStr();
            return null;
        }

        // ------------------------------------------------------------ UI

        void BuildIntroAndEndCards()
        {
            var canvas = _hud.Canvas;

            _introCard = NewOverlay(canvas, "IntroCard");
            _introTitle = AddText(_introCard.transform, new Vector2(0, 60), 32, new Color(1f, 0.78f, 0.28f), TextAnchor.MiddleCenter, "");
            _introBody = AddText(_introCard.transform, new Vector2(0, 0), 16, Color.white, TextAnchor.MiddleCenter, "");
            _introBody.GetComponent<RectTransform>().sizeDelta = new Vector2(800, 200);
            AddButton(_introCard.transform, new Vector2(0, -100), "Begin", () =>
            {
                _introCard.SetActive(false);
                // Audio gesture-unlock not strictly needed in Unity (no autoplay block),
                // but emit a noise to confirm audio is alive.
                AudioEngine.I.SkillFire("bass-rumble");
                _playing = true;
            });
            _introCard.SetActive(false);

            _endCard = NewOverlay(canvas, "EndCard");
            AddText(_endCard.transform, new Vector2(0, 60), 32, new Color(1f, 0.78f, 0.28f), TextAnchor.MiddleCenter, "Chapter Complete");
            _endBody = AddText(_endCard.transform, new Vector2(0, 0), 16, Color.white, TextAnchor.MiddleCenter, "");
            AddButton(_endCard.transform, new Vector2(0, -100), "Play Again", () =>
            {
                ProgressStore.Clear();
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            });
            _endCard.SetActive(false);
        }

        GameObject NewOverlay(Canvas canvas, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.AddComponent<Image>().color = new Color(0, 0, 0, 0.85f);
            return go;
        }

        Text AddText(Transform parent, Vector2 pos, int size, Color c, TextAnchor anchor, string body)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(800, 40);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.color = c;
            t.alignment = anchor;
            t.text = body;
            return t;
        }

        void AddButton(Transform parent, Vector2 pos, string label, System.Action onClick)
        {
            var go = new GameObject($"Btn_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(200, 44);
            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 0.78f, 0.28f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());

            var lblGo = new GameObject("Label", typeof(RectTransform));
            lblGo.transform.SetParent(go.transform, false);
            var lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var t = lblGo.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 16;
            t.fontStyle = FontStyle.Bold;
            t.color = new Color(0.07f, 0.07f, 0.07f);
            t.alignment = TextAnchor.MiddleCenter;
            t.text = label;
        }

        void BuildWarningStrip()
        {
            var canvas = _hud.Canvas;
            var go = new GameObject("WarnStrip", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 60);
            rt.sizeDelta = new Vector2(-16, 80);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.5f, 0.15f, 0.15f, 0.15f);
            _warnText = AddText(go.transform, new Vector2(0, 0), 12, new Color(1f, 0.7f, 0.7f), TextAnchor.UpperLeft, "");
            _warnText.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 0);
            _warnText.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            _warnText.GetComponent<RectTransform>().anchorMax = Vector2.one;
            _warnText.GetComponent<RectTransform>().offsetMin = new Vector2(8, 4);
            _warnText.GetComponent<RectTransform>().offsetMax = new Vector2(-8, -4);
            go.SetActive(false);
        }

        readonly List<string> _warnLog = new List<string>();
        void ShowWarn(string msg)
        {
            _warnLog.Add(msg);
            if (_warnLog.Count > 6) _warnLog.RemoveAt(0);
            if (_warnText != null)
            {
                _warnText.transform.parent.gameObject.SetActive(true);
                _warnText.text = string.Join("\n", _warnLog);
            }
        }

        void ShowEndCard(List<LootDrop> drops)
        {
            var sb = new System.Text.StringBuilder();
            if (drops.Count == 0) sb.Append("(no drops)");
            else
            {
                sb.Append("Loot: ");
                for (int i = 0; i < drops.Count; i++)
                {
                    if (i > 0) sb.Append(" · ");
                    var n = EnvelopeRegistry.Data(drops[i].ItemRef)?.Get("displayName").AsStr() ?? drops[i].ItemRef;
                    sb.Append($"{n} x{drops[i].Qty}");
                }
            }
            _endBody.text = sb.ToString();
            _endCard.SetActive(true);
            _endedCard = true;
        }

        // ------------------------------------------------------------ Game loop

        void Update()
        {
            if (!_playing) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            _state.GameTime += dt;

            ExpireBuffs();
            Regen(dt);
            TickCooldowns(dt);

            if (_rhythm.IsOpen)
            {
                if (InputBindings.WasJustPressed("AttackPrimary")) _rhythm.TryHit();
                return;
            }
            if (_dialogue.IsOpen || _endedCard) return;

            TickPlayer(dt);
            TickEnemies(dt);
            TickPoiTriggers();
        }

        void Regen(float dt)
        {
            _state.Hp = Mathf.Min(_state.HpMax, _state.Hp + _state.HpRegen * dt);
            _state.Mana = Mathf.Min(_state.ManaMax, _state.Mana + _state.ManaRegen * dt);
            // Buff-driven stat bonuses (e.g. Groove Streak +1 mana/sec).
            foreach (var b in _state.Buffs)
            {
                if (b.Effects == null) continue;
                foreach (var raw in b.Effects)
                {
                    var e = raw as Dictionary<string, object>;
                    if (e == null) continue;
                    if (e.Get("kind").AsStr() == "statBonus" &&
                        e.Get("statId").AsStr() == "riff-raisers:stat-mana" &&
                        !e.Get("isPercent").AsBool())
                    {
                        _state.Mana = Mathf.Min(_state.ManaMax, _state.Mana + (float)e.Get("amount").AsNum() * dt);
                    }
                }
            }
        }

        void TickCooldowns(float dt)
        {
            var keys = new List<string>(_state.Cooldowns.Keys);
            foreach (var k in keys) _state.Cooldowns[k] = Mathf.Max(0, _state.Cooldowns[k] - dt);
        }

        void ExpireBuffs()
        {
            int before = _state.Buffs.Count;
            _state.Buffs.RemoveAll(b => b.ExpiresAt <= _state.GameTime);
            if (_state.Buffs.Count != before) _state.SpeedMult = 1f;
        }

        void TickPlayer(float dt)
        {
            var mv = InputBindings.MoveVector();
            if (mv.sqrMagnitude > 0)
            {
                float speed = 3f * _state.SpeedMult; // AMBIGUITY: no moveSpeed on Class
                var newPos = _state.PlayerPos + mv * (speed * dt);
                newPos.x = Mathf.Clamp(newPos.x, 0.2f, 3.8f);
                newPos.y = Mathf.Clamp(newPos.y, 0.2f, 3.8f);
                _state.PlayerPos = newPos;
                _state.PlayerFacing = mv;
            }
            _playerTx.position = WorldBuilder.TileToWorld(_state.PlayerPos.x, _state.PlayerPos.y, 0.5f);
            // Orient facing arrow (player rotates around Y to point at facing).
            float ang = Mathf.Atan2(_state.PlayerFacing.x, _state.PlayerFacing.y) * Mathf.Rad2Deg;
            _playerTx.rotation = Quaternion.Euler(0, ang, 0);

            if (InputBindings.WasJustPressed("Interact"))
            {
                var npc = NearestNpc(1.4f);
                if (npc != null)
                {
                    var def = EnvelopeRegistry.Data(npc.DefId);
                    var tid = def?.Get("dialogueTreeId").AsStr();
                    if (!string.IsNullOrEmpty(tid)) _dialogue.Open(tid, npc.DefId);
                }
            }

            for (int i = 0; i < 3; i++)
            {
                if (InputBindings.WasJustPressed($"Skill{i + 1}"))
                {
                    string skId = _state.Hotbar[i];
                    if (string.IsNullOrEmpty(skId)) continue;
                    if (_state.Cooldowns.GetValueOrDefault(skId) > 0) continue;
                    var sk = EnvelopeRegistry.Get(skId);
                    if (sk == null) continue;
                    float cost = (float)(sk.Get("data").AsObj().Get("cost").AsObj()?.Get("amount")?.AsNum() ?? 0);
                    if (_state.Mana < cost) continue;
                    _state.Cooldowns[skId] = (float)(sk.Get("data").AsObj().Get("cooldown")?.AsNum() ?? 0);
                    _rhythm.Open(sk);
                }
            }
        }

        SpawnedEntity NearestNpc(float radius)
        {
            SpawnedEntity best = null; float bestD = radius;
            foreach (var e in _entities)
            {
                if (!e.Alive || e.Faction != "friendly") continue;
                float d = Vector2.Distance(_state.PlayerPos, WorldBuilder.WorldToTile(e.Tx.position));
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        void TickEnemies(float dt)
        {
            foreach (var e in _entities)
            {
                if (!e.Alive) continue;
                var def = EnvelopeRegistry.Data(e.DefId);
                if (def == null || def.Get("faction").AsStr() != "hostile") continue;
                var aggro = def.Get("behaviorConfig").AsObj()?.Get("Aggressive").AsObj();
                var patrol = def.Get("behaviorConfig").AsObj()?.Get("Patrol").AsObj();

                Vector2 ep = WorldBuilder.WorldToTile(e.Tx.position);
                Vector2 toPlayer = _state.PlayerPos - ep;
                float dist = toPlayer.magnitude;

                Vector2 newPos = ep;
                if (aggro != null && dist < (float)aggro.Get("detectRange").AsNum())
                {
                    float sp = (float)aggro.Get("speed").AsNum() * 0.25f; // tame for 4×4 map
                    if (dist > 0.001f) newPos = ep + (toPlayer / dist) * sp * dt;
                }
                else if (patrol != null)
                {
                    float r = (float)patrol.Get("radius").AsNum();
                    float ang = _state.GameTime * 0.5f + e.AnchorPos.GetHashCode();
                    var tgt = e.AnchorPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Mathf.Min(0.6f, r * 0.15f);
                    newPos = ep + (tgt - ep) * 0.5f * dt;
                }

                e.Tx.position = WorldBuilder.TileToWorld(newPos.x, newPos.y, 0.4f);
                e.AttackCooldown = Mathf.Max(0, e.AttackCooldown - dt);

                // Contact damage. AMBIGUITY: behaviorConfig has no damage field.
                if (dist < 0.5f && e.AttackCooldown == 0)
                {
                    var tags = def.Get("tags").AsArr();
                    int raw = 5;
                    if (tags != null) foreach (var t in tags) if (t.AsStr() == "treble-responsive") { raw = 10; break; }
                    float incoming = raw;
                    if (_state.AbsorbUntil > _state.GameTime && _state.Absorb > 0)
                    {
                        float soak = Mathf.Min(_state.Absorb, incoming);
                        _state.Absorb -= soak;
                        incoming -= soak;
                    }
                    _state.Hp = Mathf.Max(0, _state.Hp - incoming);
                    e.AttackCooldown = 1.0f;
                }
            }
        }

        void TickPoiTriggers()
        {
            var mapData = EnvelopeRegistry.Data(_state.MapId);
            var pois = mapData?.Get("pois").AsArr();
            if (pois == null) return;
            foreach (var raw in pois)
            {
                var poi = raw as Dictionary<string, object>;
                if (poi == null) continue;
                string evt = poi.Get("triggerEventName").AsStr();
                if (string.IsNullOrEmpty(evt)) continue;
                string pid = poi.Get("id").AsStr();
                if (_state.FiredPois.Contains(pid)) continue;
                float r = (float)(poi.Get("triggerRadius")?.AsNum() ?? 1);
                Vector2 pp = new Vector2((float)poi.Get("x").AsNum(), (float)poi.Get("y").AsNum());
                if (Vector2.Distance(_state.PlayerPos, pp) < r)
                {
                    _state.FiredPois.Add(pid);
                    EventBus.Emit("poiEntered", new Dictionary<string, object> { ["poiId"] = pid });
                    EventBus.Emit(evt, new Dictionary<string, object> { ["poiId"] = pid });
                }
            }
        }
    }
}
