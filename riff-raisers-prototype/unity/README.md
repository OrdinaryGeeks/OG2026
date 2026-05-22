# Riff Raisers — Unity 3D Prototype

A line-for-line port of the [JS prototype](../riff-raisers.html) into Unity 6,
preserving the same envelope-driven architecture. This is meant to be the
**bridge step** between a 2D HTML/Canvas prototype and a production Unity
build: same envelopes, same data-flow shape, same module boundaries — just
running inside Unity now so you can prove out scene work, art, audio, and
device input before committing to the real game's structure.

## What's in here

```
unity/
└─ Assets/
   └─ ArcadeForge/
      ├─ Editor/
      │  ├─ RiffRaisersSceneBuilder.cs   ← menu: Tools/ArcadeForge/...
      │  └─ InputSystemSetup.cs          ← installs com.unity.inputsystem, sets Active Input Handling
      └─ Runtime/
         ├─ MiniJson.cs                  ← single-file JSON parser
         ├─ ArcadeForgeData.cs           ← data layer (no Unity deps)
         ├─ ArcadeForgeView.cs           ← input (new Input System), audio, shader helper, world builder
         ├─ Bootstrap.cs                 ← main coordinator MonoBehaviour
         ├─ HudController.cs             ← Health, Resource, Hotbar, QuestLog
         ├─ RhythmPanel.cs               ← rhythm minigame + skill resolution
         ├─ DialogueOverlay.cs           ← DialogueTree walker
         └─ Resources/
            └─ RiffRaisersEnvelopes.json ← 30 envelopes, byte-identical to JS
```

The data-layer files (`MiniJson.cs`, `ArcadeForgeData.cs`) never reference
`UnityEngine.GameObject` / `MonoBehaviour` / `Canvas` — they're plain C# so
they survive the eventual migration to ScriptableObjects unchanged.

## Setup

1. **Create or open a Unity 6 project** (3D Core template is fine).
2. **Copy `unity/Assets/ArcadeForge/`** into your project's `Assets/`.
3. Wait for Unity to finish importing & compiling. The Editor script
   [`InputSystemSetup.cs`](Assets/ArcadeForge/Editor/InputSystemSetup.cs)
   auto-runs on first load: it adds `com.unity.inputsystem` to
   `Packages/manifest.json` and sets
   **Project Settings → Player → Active Input Handling = Both**. Unity
   recompiles once after this; that's expected.
4. From the top menu: **Tools → ArcadeForge → Build Riff Raisers Scene**.
   (If the dialog tells you the Input System was just configured, wait for
   the recompile and re-run.)
5. Press **Play**.

### Input System

Uses the **new Unity Input System** (`com.unity.inputsystem`) — repo-wide
rule, see [`../CLAUDE.md`](../../CLAUDE.md). InputActions are built
directly from the `InputProfile` envelope's binding paths at boot
(`<Keyboard>/w`, `<Mouse>/leftButton`, `2DVector` composite — those are
already the new system's path format), so no `.inputactions` asset file is
required. To re-run setup manually:
**Tools → ArcadeForge → Setup Input System**.

The build menu creates a minimal scene (`Assets/Scenes/RiffRaisers.unity`):
a camera, a directional light, and one GameObject with `Bootstrap.cs`.
Everything else — tiles, walls, enemies, the player, the HUD, the rhythm
panel — is constructed at runtime by `Bootstrap.Start()` from the envelope
JSON.

> If you change the envelope JSON, **you don't need to rebuild the scene**.
> Just press Play again.

## Controls

Read from the `InputProfile` envelope at boot. Currently:

| Action          | Key                |
|-----------------|--------------------|
| Move            | W / A / S / D      |
| Interact (NPC)  | E                  |
| Skill 1 / 2 / 3 | 1 / 2 / 3          |
| Rhythm hit      | Space (or mouse-1) |
| Sprint          | LeftShift          |

## The 60-second loop

1. Begin → spawns into the Dead Mall, Roadie nearby
2. Walk to the Roadie, press **E** → DialogueTree opens
3. Pick "I'm in" → `questAccepted` fires → quest's step 1 advances on close
4. Press **1** to cast Power Chord → rhythm panel opens with the
   `1-1-2-1` pattern; press Space on each note
5. Power Chord (linear shape) cures the two Shufflers in a line in front of you
6. Press **2** for Arpeggio Burst's area shape → cure the Thrasher
7. Walk into the stage-center POI → quest completes → end card with loot

Progress (challenge counter, inventory) persists to a file under
`Application.persistentDataPath`. Use **Tools → ArcadeForge → Clear Saved
Progress** to reset.

## How this becomes a template for other 2D → Unity ports

The Editor builder script ([`RiffRaisersSceneBuilder.cs`](Assets/ArcadeForge/Editor/RiffRaisersSceneBuilder.cs))
has a TEMPLATE block at the top explaining the clone procedure. Briefly:

1. Drop the new prototype's envelope JSON into
   `Assets/ArcadeForge/Runtime/Resources/`.
2. Copy & rename `RiffRaisersSceneBuilder.cs` → point its `EnvelopesResource`
   constant at the new file.
3. Add a new `Tools → ArcadeForge → Build <YourPrototype> Scene` menu item.
4. The data layer (`EnvelopeRegistry`, `EventBus`, `QuestEvaluator`,
   `LootRoller`, etc.) is **game-agnostic** — reuse it as-is.
5. If your new prototype's gameplay loop is different, copy & rename
   `Bootstrap.cs` and edit the parts that touch game-specific events
   (the hardcoded `riff-raisers:` ids in event handlers).

The reason this works as a workflow: in both the JS and Unity versions, the
*data layer* is the thing that's identical between prototypes. The view
layer is where each prototype's flavor lives. Copy view, share data.

## Known stubs / what's missing vs. the design doc

- **Co-op / WebSockets** — single-player only.
- **Leaderboards / Elo** — not wired.
- **ScalingRubric** — loaded into the Registry, applied as flat 1.0.
- **LevelCurve** — loaded but XP→level isn't computed (player stays at L1).
- **DescriptionTemplate** — loaded but unused (zombies use their static
  `displayName`).
- **PointOfInterest (standalone fast-travel)** — loaded but not surfaced in UI.
- **BuildingDefinition.interactables** — building renders, `ampPoweredOn`
  trigger is not bound.
- **Item.useEffect** — inventory accumulates, no inventory UI to use them.
- **Hotbar gating cheat** — class envelope gates Arpeggio/Shield at L3/L5;
  player stays at L1 so we unlock all three at start. Flagged inline.
- **Rhythm hit on Mouse + Space** — `AttackPrimary` binds to mouse-left in
  the envelope; an extra `<Keyboard>/space` binding is added at runtime so
  keyboard-only works. Flagged inline.
- **Enemy contact damage** — `behaviorConfig` has no damage field; hardcoded
  (Thrasher 10, Shuffler 5). Flagged inline.

All ambiguities are tagged in source with `// AMBIGUITY:` so they're
greppable when you port to a real game's data layer.

## Render-pipeline note

Unity 6's default 3D project uses URP. The `ShaderKit.Tint` helper sets both
`_BaseColor` (URP/Lit) and `_Color` (built-in Standard), so primitives
render correctly under either pipeline. If you see pink materials, you have
neither shader available — install one or check the Material conversion
status of your project.


Three things worth knowing before first run:

URP vs built-in shaders. Unity 6's 3D Core template ships URP by default. ShaderKit.Tint writes both _BaseColor (URP) and _Color (built-in) so primitives tint correctly under either. If you see pink materials, you have neither shader available.
Legacy UI font. Bars and quest text use Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"). That ships with Unity 6. If for some reason it returns null, text won't render — swap in a TMP_Text pass at that point.
Audio gesture-unlock isn't needed in Unity (no browser autoplay block), but I still kick a tone on the Begin button so a silent first cast doesn't make you wonder.