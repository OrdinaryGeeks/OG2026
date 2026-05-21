/*
 * ArcadeForge — View Layer Statics
 *   InputBindings   reads InputProfile envelopes into KeyCode tables
 *   AudioEngine     synthesizes oscillator tones, no audio assets needed
 *   ShaderKit       URP/Built-in color helper (Unity 6 ships URP by default)
 *   WorldBuilder    spawns map tiles, entities, buildings as GameObjects
 *
 * Everything here is static — instantiated once by Bootstrap.
 */
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcadeForge.Runtime
{
    // -------------------------------------------------------------------- //
    //                          InputBindings                               //
    // -------------------------------------------------------------------- //
    /// <summary>
    /// Parses InputProfile.bindings ("&lt;Keyboard&gt;/w" etc.) into KeyCodes
    /// and exposes IsDown/WasJustPressed. AttackPrimary additionally accepts
    /// Space and mouse-left so a keyboard-only player can hit rhythm notes.
    /// </summary>
    public static class InputBindings
    {
        public sealed class MoveBinding { public KeyCode Up, Down, Left, Right; }

        static readonly Dictionary<string, KeyCode> _simple = new();
        static MoveBinding _move;
        static bool _attackUsesMouseLeft;

        public static void Build(Dictionary<string, object> inputProfileEnv)
        {
            _simple.Clear();
            _move = null;
            _attackUsesMouseLeft = false;
            var data = inputProfileEnv?.Get("data").AsObj();
            var bindings = data?.Get("bindings").AsArr();
            if (bindings == null) return;
            foreach (var raw in bindings)
            {
                var b = raw as Dictionary<string, object>;
                if (b == null) continue;
                string action = b.Get("action").AsStr();
                if (b.Get("isComposite").AsBool())
                {
                    var parts = b.Get("compositeParts").AsArr();
                    var mb = new MoveBinding();
                    foreach (var raw2 in parts)
                    {
                        var p = raw2 as Dictionary<string, object>;
                        if (p == null) continue;
                        string name = p.Get("name").AsStr();
                        var key = KeyFromPath(p.Get("path").AsStr());
                        if (!key.HasValue) continue;
                        switch (name)
                        {
                            case "up": mb.Up = key.Value; break;
                            case "down": mb.Down = key.Value; break;
                            case "left": mb.Left = key.Value; break;
                            case "right": mb.Right = key.Value; break;
                        }
                    }
                    if (action == "Move") _move = mb;
                }
                else
                {
                    string path = b.Get("path").AsStr();
                    if (path == "<Mouse>/leftButton")
                    {
                        if (action == "AttackPrimary") _attackUsesMouseLeft = true;
                        continue;
                    }
                    var key = KeyFromPath(path);
                    if (key.HasValue) _simple[action] = key.Value;
                }
            }
        }

        static KeyCode? KeyFromPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            const string prefix = "<Keyboard>/";
            if (!path.StartsWith(prefix)) return null;
            string raw = path.Substring(prefix.Length);
            switch (raw.ToLowerInvariant())
            {
                case "w": return KeyCode.W;
                case "a": return KeyCode.A;
                case "s": return KeyCode.S;
                case "d": return KeyCode.D;
                case "e": return KeyCode.E;
                case "m": return KeyCode.M;
                case "1": return KeyCode.Alpha1;
                case "2": return KeyCode.Alpha2;
                case "3": return KeyCode.Alpha3;
                case "4": return KeyCode.Alpha4;
                case "space": return KeyCode.Space;
                case "leftshift": case "rightshift": return KeyCode.LeftShift;
                default:
                    if (Enum.TryParse(typeof(KeyCode), char.ToUpper(raw[0]) + raw.Substring(1), out object kc))
                        return (KeyCode)kc;
                    return null;
            }
        }

        public static Vector2 MoveVector()
        {
            if (_move == null) return Vector2.zero;
            float x = 0, y = 0;
            if (Input.GetKey(_move.Up)) y += 1;
            if (Input.GetKey(_move.Down)) y -= 1;
            if (Input.GetKey(_move.Left)) x -= 1;
            if (Input.GetKey(_move.Right)) x += 1;
            var v = new Vector2(x, y);
            if (v.sqrMagnitude > 0) v.Normalize();
            return v;
        }

        public static bool IsDown(string action) =>
            _simple.TryGetValue(action, out var k) && Input.GetKey(k);

        public static bool WasJustPressed(string action)
        {
            if (action == "AttackPrimary")
            {
                if (_attackUsesMouseLeft && Input.GetMouseButtonDown(0)) return true;
                // AMBIGUITY: prompt said Space also OK for AttackPrimary.
                if (Input.GetKeyDown(KeyCode.Space)) return true;
            }
            return _simple.TryGetValue(action, out var k) && Input.GetKeyDown(k);
        }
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
