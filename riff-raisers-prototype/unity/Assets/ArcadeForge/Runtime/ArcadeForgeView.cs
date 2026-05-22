/*
 * ArcadeForge — View Layer Statics
 *   InputBindings   builds InputActions from the InputProfile envelope
 *                   (new Unity Input System — required, see CLAUDE.md)
 *   AudioEngine     synthesizes oscillator tones, no audio assets needed
 *   ShaderKit       URP/Built-in color helper (Unity 6 ships URP by default)
 *   WorldBuilder    spawns map tiles, entities, buildings as GameObjects
 *
 * Everything here is static — instantiated once by Bootstrap.
 */
using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ArcadeForge.Runtime
{
    // -------------------------------------------------------------------- //
    //                          InputBindings                               //
    // -------------------------------------------------------------------- //
    /// <summary>
    /// Builds Unity InputActions directly from the InputProfile envelope.
    /// The envelope's binding paths ("&lt;Keyboard&gt;/w", "&lt;Mouse&gt;/leftButton",
    /// composite "2DVector") ARE the new Input System's path format — no
    /// translation needed. AttackPrimary gets an extra Space binding so a
    /// keyboard-only player can still hit rhythm notes.
    ///
    /// Requires `com.unity.inputsystem` and "Input System Package" / "Both"
    /// in Project Settings → Player → Active Input Handling. The Editor
    /// script ArcadeForge/Editor/InputSystemSetup.cs handles both.
    /// </summary>
    public static class InputBindings
    {
#if ENABLE_INPUT_SYSTEM
        static InputActionMap _map;
        static InputAction _move;
        static readonly Dictionary<string, InputAction> _actions = new();

        public static void Build(Dictionary<string, object> inputProfileEnv)
        {
            _map?.Disable();
            _actions.Clear();
            _move = null;

            var data = inputProfileEnv?.Get("data").AsObj();
            string mapName = data?.Get("actionMap").AsStr() ?? "Player";
            _map = new InputActionMap(mapName);

            var bindings = data?.Get("bindings").AsArr();
            if (bindings == null) { _map.Enable(); return; }

            foreach (var raw in bindings)
            {
                var b = raw as Dictionary<string, object>;
                if (b == null) continue;
                string action = b.Get("action").AsStr();

                if (b.Get("isComposite").AsBool())
                {
                    var parts = b.Get("compositeParts").AsArr();
                    var ia = _map.AddAction(action, InputActionType.Value);
                    ia.expectedControlType = "Vector2";
                    string composite = b.Get("compositeName").AsStr() ?? "2DVector";
                    var chain = ia.AddCompositeBinding(composite);
                    if (parts != null)
                    {
                        foreach (var raw2 in parts)
                        {
                            var p = raw2 as Dictionary<string, object>;
                            if (p == null) continue;
                            chain = chain.With(p.Get("name").AsStr(), p.Get("path").AsStr());
                        }
                    }
                    if (action == "Move") _move = ia;
                    _actions[action] = ia;
                }
                else
                {
                    string path = b.Get("path").AsStr();
                    if (string.IsNullOrEmpty(path)) continue;
                    var ia = _map.AddAction(action, InputActionType.Button);
                    ia.AddBinding(path);
                    _actions[action] = ia;
                }
            }

            // AMBIGUITY: prompt allows Space as AttackPrimary fallback so
            // keyboard-only play still works during the rhythm minigame.
            if (_actions.TryGetValue("AttackPrimary", out var attack))
                attack.AddBinding("<Keyboard>/space");

            _map.Enable();
        }

        public static Vector2 MoveVector() =>
            _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;

        public static bool IsDown(string action) =>
            _actions.TryGetValue(action, out var a) && a.IsPressed();

        public static bool WasJustPressed(string action) =>
            _actions.TryGetValue(action, out var a) && a.WasPressedThisFrame();
#else
        // Legacy/no-InputSystem stubs — visible at compile time so the rest
        // of the codebase compiles, but every call surfaces the requirement.
        const string ERR =
            "[ArcadeForge] Riff Raisers requires the new Input System.\n" +
            "Run: Tools → ArcadeForge → Setup Input System\n" +
            "or set Project Settings → Player → Active Input Handling to " +
            "'Input System Package' / 'Both'.\n" +
            "See c:/MayProjects/CLAUDE.md.";

        public static void Build(Dictionary<string, object> _) => throw new Exception(ERR);
        public static Vector2 MoveVector() { Debug.LogError(ERR); return Vector2.zero; }
        public static bool IsDown(string _) { Debug.LogError(ERR); return false; }
        public static bool WasJustPressed(string _) { Debug.LogError(ERR); return false; }
#endif
    }

    // -------------------------------------------------------------------- //
    //                            AudioEngine                               //
    // -------------------------------------------------------------------- //
    /// <summary>Synthesizes short tones at runtime via AudioClip.Create.</summary>
    public class AudioEngine : MonoBehaviour
    {
        public static AudioEngine I { get; private set; }
        AudioSource _src;

        void Awake()
        {
            I = this;
            _src = gameObject.AddComponent<AudioSource>();
            _src.spatialBlend = 0f;
            _src.volume = 0.4f;
        }

        public void NoteHit(string quality)
        {
            float f = quality == "Perfect" ? 880f : quality == "Good" ? 660f : 220f;
            PlayTone(f, 0.08f, "square");
        }

        public void SkillFire(string track)
        {
            float f = track == "bass-rumble" ? 110f : track == "treble-blast" ? 660f : 440f;
            PlayTone(f, 0.4f, "saw");
        }

        public void Cure()
        {
            PlayTone(523f, 0.12f, "square");
        }

        public void Streak() => PlayTone(988f, 0.2f, "tri");

        void PlayTone(float freq, float dur, string wave)
        {
            const int sr = 44100;
            int samples = Mathf.Max(1, (int)(sr * dur));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float x = freq * t;
                float v;
                switch (wave)
                {
                    case "saw":    v = 2f * (x - Mathf.Floor(x + 0.5f)); break;
                    case "tri":    v = 1f - 4f * Mathf.Abs(Mathf.Round(x) - x); break;
                    case "square": v = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * x)); break;
                    default:       v = Mathf.Sin(2f * Mathf.PI * x); break;
                }
                // Quick attack + exponential decay for a beep-ish envelope.
                float env = Mathf.Min(1f, t * 200f) * Mathf.Exp(-3f * t);
                data[i] = v * env * 0.5f;
            }
            var clip = AudioClip.Create($"tone-{freq}", samples, 1, sr, false);
            clip.SetData(data, 0);
            _src.PlayOneShot(clip);
        }
    }

    // -------------------------------------------------------------------- //
    //                             ShaderKit                                //
    // -------------------------------------------------------------------- //
    /// <summary>Cross-pipeline color setter — works in built-in AND URP.</summary>
    public static class ShaderKit
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId     = Shader.PropertyToID("_Color");

        public static void Tint(Renderer r, Color c)
        {
            if (r == null) return;
            var mat = r.material;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, c);
            if (mat.HasProperty(ColorId))     mat.SetColor(ColorId, c);
        }

        public static void Tint(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) Tint(r, c);
        }
    }

    // -------------------------------------------------------------------- //
    //                            WorldBuilder                              //
    // -------------------------------------------------------------------- //
    public sealed class SpawnedEntity
    {
        public string DefId;
        public string ArmorTypeId;
        public string Faction;
        public Transform Tx;
        public float Hp;
        public float MaxHp;
        public Vector2 AnchorPos;
        public float AttackCooldown;
        public float FlashUntil;
        public bool Alive = true;
        public string SpawnPoiId;
    }

    public sealed class WorldRoots
    {
        public Transform World;
        public Transform Tiles;
        public Transform Entities;
        public Transform Buildings;
    }

    public static class WorldBuilder
    {
        public const float TileSize = 1.5f;

        public static WorldRoots BuildScene(string mapId, string placementId, List<SpawnedEntity> spawned)
        {
            var roots = new WorldRoots();
            roots.World = new GameObject("World").transform;
            roots.Tiles = new GameObject("Tiles").transform; roots.Tiles.SetParent(roots.World);
            roots.Entities = new GameObject("Entities").transform; roots.Entities.SetParent(roots.World);
            roots.Buildings = new GameObject("Buildings").transform; roots.Buildings.SetParent(roots.World);

            var mapData = EnvelopeRegistry.Data(mapId);
            if (mapData == null) return roots;

            int width = (int)mapData.Get("width").AsNum();
            int height = (int)mapData.Get("height").AsNum();
            var tiles = mapData.Get("tiles").AsArr();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var tile = (tiles[y * width + x] as Dictionary<string, object>);
                    string t = tile?.Get("t").AsStr() ?? "floor";
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = $"tile_{x}_{y}_{t}";
                    go.transform.SetParent(roots.Tiles);
                    go.transform.position = TileToWorld(x + 0.5f, y + 0.5f, 0f);
                    if (t == "wall")
                    {
                        go.transform.localScale = new Vector3(TileSize, TileSize * 1.5f, TileSize);
                        go.transform.position = TileToWorld(x + 0.5f, y + 0.5f, TileSize * 0.75f);
                        ShaderKit.Tint(go, new Color(0.16f, 0.12f, 0.09f));
                    }
                    else if (t == "stairsUp")
                    {
                        go.transform.localScale = new Vector3(TileSize, 0.1f, TileSize);
                        ShaderKit.Tint(go, new Color(0.27f, 0.27f, 0.27f));
                    }
                    else
                    {
                        go.transform.localScale = new Vector3(TileSize, 0.05f, TileSize);
                        ShaderKit.Tint(go, new Color(0.23f, 0.19f, 0.14f));
                    }
                }
            }

            // POI markers + entity spawns.
            var pois = mapData.Get("pois").AsArr();
            if (pois != null)
            {
                foreach (var raw in pois)
                {
                    var poi = raw as Dictionary<string, object>;
                    if (poi == null) continue;

                    // Stage center: draw a glowing ring (a flat cylinder).
                    if (poi.Get("id").AsStr() == "stage-center")
                    {
                        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        ring.name = "stage-center-ring";
                        ring.transform.SetParent(roots.Tiles);
                        float r = (float)(poi.Get("triggerRadius")?.AsNum() ?? 1.5);
                        ring.transform.localScale = new Vector3(r * TileSize * 2f, 0.02f, r * TileSize * 2f);
                        ring.transform.position = TileToWorld(
                            (float)poi.Get("x").AsNum(),
                            (float)poi.Get("y").AsNum(),
                            0.02f);
                        ShaderKit.Tint(ring, new Color(1f, 0.78f, 0.28f, 0.5f));
                        UnityEngine.Object.Destroy(ring.GetComponent<Collider>());
                    }

                    // Spawn entities from spawn:<id> tags.
                    var tags = poi.Get("tags").AsArr();
                    if (tags == null) continue;
                    foreach (var t in tags)
                    {
                        var s = t.AsStr() ?? "";
                        if (!s.StartsWith("spawn:")) continue;
                        var defId = s.Substring("spawn:".Length);
                        var ent = SpawnEntity(defId, poi, roots.Entities);
                        if (ent != null) spawned.Add(ent);
                    }
                }
            }

            // Placements.
            if (!string.IsNullOrEmpty(placementId))
            {
                var pData = EnvelopeRegistry.Data(placementId);
                var placements = pData?.Get("placements").AsArr();
                if (placements != null)
                {
                    foreach (var raw in placements)
                    {
                        var p = raw as Dictionary<string, object>;
                        if (p == null) continue;
                        var defEnv = EnvelopeRegistry.Get(p.Get("buildingId").AsStr());
                        if (defEnv == null) continue;
                        var fp = defEnv.Get("data").AsObj().Get("footprint").AsObj();
                        float w = (float)fp.Get("width").AsNum();
                        float dpt = (float)fp.Get("depth").AsNum();
                        float ht = (float)(fp.Get("height")?.AsNum() ?? w);
                        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        go.name = defEnv.Get("name").AsStr() ?? "Building";
                        go.transform.SetParent(roots.Buildings);
                        go.transform.localScale = new Vector3(w * TileSize, ht * TileSize * 0.4f, dpt * TileSize);
                        go.transform.position = TileToWorld(
                            (float)p.Get("x").AsNum(),
                            (float)p.Get("z").AsNum(),
                            ht * TileSize * 0.2f);
                        ShaderKit.Tint(go, new Color(0.40f, 0.31f, 0.22f));
                    }
                }
            }

            return roots;
        }

        public static Vector3 TileToWorld(float tx, float ty, float h)
        {
            // (tile.x, tile.y) → world (X, Z) with map (0,0) at world origin.
            return new Vector3(tx * TileSize, h, ty * TileSize);
        }

        public static Vector2 WorldToTile(Vector3 w) =>
            new Vector2(w.x / TileSize, w.z / TileSize);

        static SpawnedEntity SpawnEntity(string defId, Dictionary<string, object> poi, Transform parent)
        {
            var defEnv = EnvelopeRegistry.Get(defId);
            if (defEnv == null) return null;
            var d = defEnv.Get("data").AsObj();
            string faction = d.Get("faction").AsStr() ?? "neutral";

            float maxHp = 100f;
            var x = d.Get("xExtensions").AsObj();
            var hpRangeId = x?.Get("hpRangeId").AsStr();
            if (!string.IsNullOrEmpty(hpRangeId)) maxHp = RandomRangeRoller.Roll(hpRangeId);
            string armorId = x?.Get("armorTypeId").AsStr();

            var go = GameObject.CreatePrimitive(faction == "friendly" ? PrimitiveType.Capsule : PrimitiveType.Sphere);
            go.name = d.Get("displayName").AsStr() ?? defId;
            go.transform.SetParent(parent);
            float px = (float)poi.Get("x").AsNum();
            float py = (float)poi.Get("y").AsNum();
            go.transform.position = TileToWorld(px, py, 0.4f);
            go.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

            Color c = new Color(0.5f, 0.5f, 0.5f);
            var tags = d.Get("tags").AsArr();
            if (faction == "friendly") c = new Color(0.49f, 0.99f, 0.49f);
            else if (TagsContain(tags, "treble-responsive")) c = new Color(0.88f, 0.24f, 0.24f);
            else if (TagsContain(tags, "bass-responsive")) c = new Color(0.63f, 0.25f, 0.75f);
            ShaderKit.Tint(go, c);

            return new SpawnedEntity
            {
                DefId = defId,
                ArmorTypeId = armorId,
                Faction = faction,
                Tx = go.transform,
                Hp = maxHp,
                MaxHp = maxHp,
                AnchorPos = new Vector2(px, py),
                SpawnPoiId = poi.Get("id").AsStr()
            };
        }

        static bool TagsContain(List<object> tags, string needle)
        {
            if (tags == null) return false;
            foreach (var t in tags) if (t.AsStr() == needle) return true;
            return false;
        }
    }
}
