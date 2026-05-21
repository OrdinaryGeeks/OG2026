/* ============================================================================
 * Riff Raisers — 2D HTML/JS prototype
 *
 *   +----------------------- DATA LAYER (no DOM) ---------------------------+
 *   | Registry  EventBus  ConditionEvaluator  QuestEvaluator  LootRoller    |
 *   | RandomRange  DamageResolver  ProgressStore (localStorage I/O only)    |
 *   +----------------------------------------------------------------------+
 *                                  ^
 *                                  | reads / emits events
 *                                  |
 *   +----------------------- VIEW LAYER (DOM/Canvas) -----------------------+
 *   | InputBindings  AudioEngine  RhythmPanel                               |
 *   | WorldBuilder  EntitySpawner  Renderer  HudRenderer                    |
 *   | Bootstrap (load → spawn → loop)                                       |
 *   +----------------------------------------------------------------------+
 *
 * README -----------------------------------------------------------------
 * Run:        Open riff-raisers.html in a browser. No server required.
 *             (Envelopes are embedded as JS literals so file:// works —
 *             browsers block fetch() against file:// URLs.)
 * Envelopes:  Inline below in ENVELOPES_RAW — verbatim copy of the
 *             ArcadeForge JSON from the design prompt.
 * Keybinds:   Read from the InputProfile envelope at Bootstrap time:
 *               Move        W / A / S / D     (composite 2DVector)
 *               Skill1..3   1 / 2 / 3         (rhythm prompt opens)
 *               Interact    E                 (talk to NPC)
 *               AttackPrimary mouse-left      (also accepts Space — see
 *                                              AMBIGUITY note below)
 * Stubbed:    See "WHAT'S MISSING" comment at bottom.
 * Storage:    localStorage key 'riff-raisers/progress/v1'.
 *
 * AMBIGUITY summary (all flagged inline with `// AMBIGUITY:` too):
 *   • Player move-speed: no field in ClassDefinition; hardcoded 3 tiles/s.
 *   • Enemy contact damage: behaviorConfig has no damage field; hardcoded.
 *   • Rhythm pattern grammar: "1-1-2-1" interpreted as 1-indexed lane
 *     numbers; "hold-N" as a single sustained note for N beats.
 *   • AttackPrimary binds to <Mouse>/leftButton; the prompt says rhythm
 *     hit is "Space (or whatever AttackPrimary binds to)" — we accept
 *     BOTH so a keyboard-only player isn't locked out.
 *   • ScalingRubric currently applied as flat 1.0 (single-chapter demo).
 * ----------------------------------------------------------------------*/

'use strict';

// ============================================================================
// EMBEDDED ENVELOPES (verbatim from design prompt — do not modify)
// ============================================================================

const ENVELOPES_RAW = [
  { "$schema": "arcadeforge.v1", "kind": "GameManifest", "id": "riff-raisers:manifest", "gameId": "riff-raisers", "version": 1, "name": "Riff Raisers", "tags": ["demo","rhythm","co-op"],
    "data": { "gameId": "riff-raisers", "displayName": "Riff Raisers", "description": "Pick a track. Hit the notes. Cure the wasteland.",
      "supportedModes": ["singleplayer","multiplayer-coop"], "hasCampaign": true, "campaignSupportsMultiplayer": true,
      "minPlayers": 1, "maxPlayers": 4, "iconRef": "icons/riff-raisers.png", "splashRef": "splash/riff-raisers.png",
      "files": {}, "xExtensions": { "trackList": ["bass-rumble","treble-blast","harmonic-soothe"] } } },

  { "$schema": "arcadeforge.v1", "kind": "StatDefinition", "id": "riff-raisers:stat-hp", "gameId": "riff-raisers", "version": 1, "name": "Hit Points",
    "data": { "displayName": "Hit Points", "abbreviation": "HP", "min": 0, "max": 999, "default": 100, "regenPerSec": 1, "isResource": false, "uiColor": "#E03E3E" } },

  { "$schema": "arcadeforge.v1", "kind": "StatDefinition", "id": "riff-raisers:stat-mana", "gameId": "riff-raisers", "version": 1, "name": "Resonance",
    "data": { "displayName": "Resonance", "abbreviation": "RES", "min": 0, "max": 100, "default": 50, "regenPerSec": 4, "isResource": true, "uiColor": "#3E8EE0" } },

  { "$schema": "arcadeforge.v1", "kind": "ArmorType", "id": "riff-raisers:armor-infected-flesh", "gameId": "riff-raisers", "version": 1, "name": "Infected Flesh",
    "data": { "displayName": "Infected Flesh", "description": "Sonic damage breaks the disease's hold; this is the 'armor' worn by zombies." } },

  { "$schema": "arcadeforge.v1", "kind": "ArmorType", "id": "riff-raisers:armor-denim", "gameId": "riff-raisers", "version": 1, "name": "Vintage Denim",
    "data": { "displayName": "Vintage Denim", "description": "Worn by survivors. Dampens feedback." } },

  { "$schema": "arcadeforge.v1", "kind": "DamageType", "id": "riff-raisers:dmg-sonic", "gameId": "riff-raisers", "version": 1, "name": "Sonic",
    "data": { "displayName": "Sonic", "uiColor": "#FFC847", "vfxKey": "vfx_sonic_wave",
      "matrix": { "riff-raisers:armor-infected-flesh": 2.0, "riff-raisers:armor-denim": 0.25 } } },

  { "$schema": "arcadeforge.v1", "kind": "LevelCurve", "id": "riff-raisers:curve-default", "gameId": "riff-raisers", "version": 1, "name": "Default XP Curve",
    "data": { "maxLevel": 20, "keyframes": [
      { "time": 1, "value": 0, "inTangent": 0, "outTangent": 250 },
      { "time": 10, "value": 12500, "inTangent": 500, "outTangent": 500 },
      { "time": 20, "value": 50000, "inTangent": 750, "outTangent": 0 } ] } },

  { "$schema": "arcadeforge.v1", "kind": "ScalingRubric", "id": "riff-raisers:scaling-default", "gameId": "riff-raisers", "version": 1, "name": "Default Scaling",
    "data": { "combineMode": "multiply",
      "byGameTime":    { "keyframes": [{ "time": 0, "value": 1.0 }, { "time": 600, "value": 1.5 }] },
      "byPlayerLevel": { "keyframes": [{ "time": 1, "value": 1.0 }, { "time": 20,  "value": 2.0 }] },
      "byZoneLevel":   { "keyframes": [{ "time": 1, "value": 1.0 }, { "time": 5,   "value": 1.8 }] },
      "appliesTo": { "enemyHp": true, "enemyDamage": true, "lootDropRate": false, "lootTier": true } } },

  { "$schema": "arcadeforge.v1", "kind": "RandomRangeDefinition", "id": "riff-raisers:range-zombie-hp", "gameId": "riff-raisers", "version": 1, "name": "Zombie HP Range",
    "data": { "statId": "riff-raisers:stat-hp", "min": 40, "max": 90, "distribution": "gaussian", "gaussianSigma": 8 } },

  { "$schema": "arcadeforge.v1", "kind": "DescriptionTemplate", "id": "riff-raisers:desc-zombie-name", "gameId": "riff-raisers", "version": 1, "name": "Zombie Name Generator",
    "data": { "template": "The {adj} {role}",
      "buckets": { "adj": ["Wailing","Strumming","Distorted","Encored"], "role": ["Roadie","Crowdgoer","Bouncer","Stagehand"] },
      "weights": { "adj": [1.0, 1.5, 0.5, 0.25], "role": [1.0, 2.0, 0.5, 0.5] } } },

  { "$schema": "arcadeforge.v1", "kind": "BonusDefinition", "id": "riff-raisers:bonus-groove-streak", "gameId": "riff-raisers", "version": 1, "name": "Groove Streak",
    "data": { "displayName": "Groove Streak", "description": "Five clean note-hits in a row. +15% move speed and +1 Resonance/sec for 10s.",
      "duration": 10, "stacking": "replace",
      "effects": [
        { "kind": "speedBonus", "amount": 0.15, "isPercent": true },
        { "kind": "statBonus", "statId": "riff-raisers:stat-mana", "amount": 1, "isPercent": false } ] } },

  { "$schema": "arcadeforge.v1", "kind": "SkillDefinition", "id": "riff-raisers:skill-power-chord", "gameId": "riff-raisers", "version": 1, "name": "Power Chord",
    "data": { "displayName": "Power Chord", "description": "A directional sonic wave. Wakes Shufflers in a line in front of you.",
      "cost": { "statId": "riff-raisers:stat-mana", "amount": 10 }, "cooldown": 0.5, "range": 12, "castTime": 0.2, "animationKey": "riff_strum",
      "damage": { "amount": 25, "damageTypeId": "riff-raisers:dmg-sonic", "shape": "linear", "shapeParams": { "length": 12, "width": 2 } },
      "tags": ["bass","directional"], "xExtensions": { "track": "bass-rumble", "rhythmPattern": "1-1-2-1" } } },

  { "$schema": "arcadeforge.v1", "kind": "SkillDefinition", "id": "riff-raisers:skill-arpeggio-burst", "gameId": "riff-raisers", "version": 1, "name": "Arpeggio Burst",
    "data": { "displayName": "Arpeggio Burst", "description": "A spherical pulse. Wakes Thrashers in a radius around you.",
      "cost": { "statId": "riff-raisers:stat-mana", "amount": 25 }, "cooldown": 4, "range": 0, "castTime": 0.5, "animationKey": "riff_arp",
      "damage": { "amount": 40, "damageTypeId": "riff-raisers:dmg-sonic", "shape": "area", "shapeParams": { "radius": 5, "falloffCurve": "linear" } },
      "prerequisites": ["riff-raisers:skill-power-chord"], "tags": ["treble","aoe"],
      "xExtensions": { "track": "treble-blast", "rhythmPattern": "3-3-3-3-1" } } },

  { "$schema": "arcadeforge.v1", "kind": "SkillDefinition", "id": "riff-raisers:skill-feedback-shield", "gameId": "riff-raisers", "version": 1, "name": "Feedback Shield",
    "data": { "displayName": "Feedback Shield", "description": "A standing wall of feedback that absorbs zombie lunges.",
      "cost": { "statId": "riff-raisers:stat-mana", "amount": 20 }, "cooldown": 8, "range": 0, "castTime": 0.3, "animationKey": "riff_hold",
      "shielding": { "shape": "area", "radius": 4, "absorbAmount": 60, "duration": 5 },
      "percentModifiers": { "incomingDamageReduction": 0.5, "durationSec": 5 },
      "prerequisites": ["riff-raisers:skill-power-chord"], "tags": ["defensive"],
      "xExtensions": { "track": "harmonic-soothe", "rhythmPattern": "hold-4" } } },

  { "$schema": "arcadeforge.v1", "kind": "ClassDefinition", "id": "riff-raisers:class-riffmancer", "gameId": "riff-raisers", "version": 1, "name": "Riffmancer",
    "data": { "displayName": "Riffmancer", "description": "Wasteland axe-hero. Reads rhythm prompts; converts them into cures.",
      "baseStats": { "riff-raisers:stat-hp": 100, "riff-raisers:stat-mana": 50 },
      "perLevelDelta": { "riff-raisers:stat-hp": 10, "riff-raisers:stat-mana": 5 },
      "grantedSkills": [
        { "skillId": "riff-raisers:skill-power-chord", "atLevel": 1 },
        { "skillId": "riff-raisers:skill-arpeggio-burst", "atLevel": 3 },
        { "skillId": "riff-raisers:skill-feedback-shield", "atLevel": 5 } ] } },

  { "$schema": "arcadeforge.v1", "kind": "ItemDefinition", "id": "riff-raisers:item-guitar-shredder", "gameId": "riff-raisers", "version": 1, "name": "Shredder",
    "data": { "displayName": "The Shredder", "description": "Battered six-string. Your starter axe.", "category": "weapon",
      "stackable": false, "maxStack": 1, "rarity": "common", "value": 50,
      "statBonuses": { "riff-raisers:stat-mana": 5 } } },

  { "$schema": "arcadeforge.v1", "kind": "ItemDefinition", "id": "riff-raisers:item-amp-pack", "gameId": "riff-raisers", "version": 1, "name": "Amp Pack",
    "data": { "displayName": "Amp Pack", "description": "Restores 30 Resonance on use.", "category": "consumable",
      "stackable": true, "maxStack": 10, "rarity": "common", "value": 15,
      "useEffect": { "kind": "heal", "config": { "statId": "riff-raisers:stat-mana", "amount": 30 } } } },

  { "$schema": "arcadeforge.v1", "kind": "ItemDefinition", "id": "riff-raisers:item-denim-jacket", "gameId": "riff-raisers", "version": 1, "name": "Vintage Denim Jacket",
    "data": { "displayName": "Vintage Denim Jacket", "description": "Cuts off-tone feedback. +20 HP, denim armor.",
      "category": "armor", "armorTypeId": "riff-raisers:armor-denim",
      "stackable": false, "maxStack": 1, "rarity": "uncommon", "value": 80,
      "statBonuses": { "riff-raisers:stat-hp": 20 } } },

  { "$schema": "arcadeforge.v1", "kind": "ItemDefinition", "id": "riff-raisers:item-pick-of-purity", "gameId": "riff-raisers", "version": 1, "name": "Pick of Purity",
    "data": { "displayName": "Pick of Purity", "description": "Quest reward. Strums clean even through static.",
      "category": "questItem", "stackable": false, "maxStack": 1, "rarity": "rare", "value": 0 } },

  { "$schema": "arcadeforge.v1", "kind": "ItemDefinition", "id": "riff-raisers:item-echo-charm", "gameId": "riff-raisers", "version": 1, "name": "Echo Charm",
    "data": { "displayName": "Echo Charm", "description": "A pendant of crushed delay pedals. Cosmetic.",
      "category": "misc", "stackable": false, "maxStack": 1, "rarity": "common", "value": 5 } },

  { "$schema": "arcadeforge.v1", "kind": "LootTable", "id": "riff-raisers:loot-zombie-drop", "gameId": "riff-raisers", "version": 1, "name": "Cured Zombie Drops",
    "data": { "rolls": { "min": 1, "max": 2 },
      "entries": [
        { "weight": 1.0, "itemRef": "riff-raisers:item-amp-pack", "minQty": 1, "maxQty": 1 },
        { "weight": 0.25, "itemRef": "riff-raisers:item-denim-jacket", "minQty": 1, "maxQty": 1 },
        { "weight": 0.10, "itemRef": "riff-raisers:item-pick-of-purity", "minQty": 1, "maxQty": 1,
          "conditions": ["questActive:riff-raisers:quest-revive-the-band"] } ] } },

  { "$schema": "arcadeforge.v1", "kind": "EntityDefinition", "id": "riff-raisers:entity-shuffler", "gameId": "riff-raisers", "version": 1, "name": "Shuffler",
    "data": { "displayName": "Shuffler", "faction": "hostile",
      "behaviorTree": ["Patrol","Aggressive"],
      "behaviorConfig": { "Patrol": { "radius": 4, "waitSec": 1.5 }, "Aggressive": { "detectRange": 8, "speed": 2.0 } },
      "lootTableId": "riff-raisers:loot-zombie-drop",
      "tags": ["zombie","bass-responsive"],
      "xExtensions": { "wakeWith": "bass-rumble", "armorTypeId": "riff-raisers:armor-infected-flesh", "hpRangeId": "riff-raisers:range-zombie-hp" } } },

  { "$schema": "arcadeforge.v1", "kind": "EntityDefinition", "id": "riff-raisers:entity-thrasher", "gameId": "riff-raisers", "version": 1, "name": "Thrasher",
    "data": { "displayName": "Thrasher", "faction": "hostile",
      "behaviorTree": ["Aggressive"],
      "behaviorConfig": { "Aggressive": { "detectRange": 12, "speed": 4.0, "lungeRange": 3 } },
      "lootTableId": "riff-raisers:loot-zombie-drop",
      "tags": ["zombie","treble-responsive"],
      "xExtensions": { "wakeWith": "treble-blast", "armorTypeId": "riff-raisers:armor-infected-flesh", "hpRangeId": "riff-raisers:range-zombie-hp" } } },

  { "$schema": "arcadeforge.v1", "kind": "EntityDefinition", "id": "riff-raisers:entity-roadie", "gameId": "riff-raisers", "version": 1, "name": "Roadie",
    "data": { "displayName": "Roadie", "faction": "friendly",
      "behaviorTree": ["Dialogue"], "behaviorConfig": { "Dialogue": { "approachRadius": 2.5 } },
      "lootTableId": null, "dialogueTreeId": "riff-raisers:dialogue-roadie-intro",
      "tags": ["npc","quest-giver"] } },

  { "$schema": "arcadeforge.v1", "kind": "BuildingDefinition", "id": "riff-raisers:building-amp-stack", "gameId": "riff-raisers", "version": 1, "name": "Amp Stack",
    "data": { "displayName": "Amp Stack", "footprint": { "width": 2, "depth": 2, "height": 3 },
      "interactables": [ { "id": "amp-power-switch", "x": 0, "y": 0.5, "z": 0.9, "kind": "trigger", "triggerEventName": "ampPoweredOn" } ] } },

  { "$schema": "arcadeforge.v1", "kind": "MapDefinition", "id": "riff-raisers:map-dead-mall", "gameId": "riff-raisers", "version": 1, "name": "Dead Mall", "tags": ["dungeon","chapter-1"],
    "data": { "kind": "dungeon", "width": 4, "height": 4, "parentMapId": null, "tileSet": "wasteland-mall",
      "tiles": [
        {"t":"floor"},{"t":"floor"},{"t":"floor"},{"t":"wall"},
        {"t":"floor"},{"t":"floor"},{"t":"floor"},{"t":"floor"},
        {"t":"floor"},{"t":"floor"},{"t":"floor"},{"t":"floor"},
        {"t":"wall"},{"t":"floor"},{"t":"floor"},{"t":"stairsUp"} ],
      "pois": [
        { "id": "spawn-roadie", "x": 0.5, "y": 0.5, "icon": "poi-npc", "label": "Roadie", "tags": ["spawn:riff-raisers:entity-roadie"] },
        { "id": "spawn-shuf-1", "x": 1.5, "y": 1.5, "icon": "poi-enemy", "label": "Shuffler", "tags": ["spawn:riff-raisers:entity-shuffler"] },
        { "id": "spawn-shuf-2", "x": 0.5, "y": 2.5, "icon": "poi-enemy", "label": "Shuffler", "tags": ["spawn:riff-raisers:entity-shuffler"] },
        { "id": "spawn-thrash", "x": 3.5, "y": 1.5, "icon": "poi-enemy", "label": "Thrasher", "tags": ["spawn:riff-raisers:entity-thrasher"] },
        { "id": "stage-center", "x": 2.0, "y": 2.0, "icon": "poi-stage", "label": "Center Stage",
          "triggerEventName": "enterStage", "triggerRadius": 1.5, "tags": ["quest:riff-raisers:quest-revive-the-band"] } ],
      "ambient": { "musicKey": "dead_mall_ambient", "lightTint": "#7A5C2E", "weather": "dust" } } },

  { "$schema": "arcadeforge.v1", "kind": "PointOfInterest", "id": "riff-raisers:poi-stage-fast-travel", "gameId": "riff-raisers", "version": 1, "name": "Center Stage (Fast Travel)",
    "data": { "worldPos": { "x": 2.0, "y": 2.0, "z": 0 }, "mapIcon": "poi-stage", "label": "Center Stage",
      "triggerEventName": "fastTravelStage", "triggerRadius": 1.0, "tags": ["fast-travel","map:riff-raisers:map-dead-mall"] } },

  { "$schema": "arcadeforge.v1", "kind": "PlacementDefinition", "id": "riff-raisers:placement-dead-mall", "gameId": "riff-raisers", "version": 1, "name": "Dead Mall Placements",
    "data": { "mapId": "riff-raisers:map-dead-mall",
      "placements": [ { "buildingId": "riff-raisers:building-amp-stack", "x": 2.0, "y": 0.0, "z": 2.0, "rotationDeg": 0, "scale": 1.0, "tags": ["stage-prop"] } ] } },

  { "$schema": "arcadeforge.v1", "kind": "DialogueTree", "id": "riff-raisers:dialogue-roadie-intro", "gameId": "riff-raisers", "version": 1, "name": "Roadie Intro",
    "data": { "rootNodeId": "n1",
      "nodes": [
        { "id": "n1", "speakerId": "riff-raisers:entity-roadie",
          "text": "The band went zombie. The crowd too. Grab the axe — play the right tracks and we get our friends back.",
          "choices": [
            { "text": "I'm in. Hand me the Shredder.", "nextNodeId": "n2",
              "sideEffectEvent": "questAccepted", "sideEffectPayload": { "questId": "riff-raisers:quest-revive-the-band" } },
            { "text": "Not today.", "nextNodeId": null } ] },
        { "id": "n2", "speakerId": "riff-raisers:entity-roadie",
          "text": "Bass for the Shufflers, treble for the Thrashers. Don't mix 'em up.",
          "choices": [ { "text": "Got it.", "nextNodeId": null } ] } ] } },

  { "$schema": "arcadeforge.v1", "kind": "QuestDefinition", "id": "riff-raisers:quest-revive-the-band", "gameId": "riff-raisers", "version": 1, "name": "Revive the Band",
    "data": { "name": "Revive the Band", "description": "Cure the band members at the Dead Mall stage.",
      "steps": [
        { "id": "step1", "type": "talkTo", "targetId": "riff-raisers:entity-roadie", "count": 1, "description": "Talk to the Roadie.", "nextStepIds": ["step2"] },
        { "id": "step2", "type": "kill", "targetId": "riff-raisers:entity-shuffler", "count": 2, "description": "Wake 2 Shufflers.", "nextStepIds": ["step3"] },
        { "id": "step3", "type": "kill", "targetId": "riff-raisers:entity-thrasher", "count": 1, "description": "Wake 1 Thrasher.", "nextStepIds": ["step4"] },
        { "id": "step4", "type": "reach", "targetId": "stage-center", "count": 1, "description": "Take the stage.", "nextStepIds": [] } ],
      "rewardLootTableId": "riff-raisers:loot-zombie-drop",
      "rewardXp": 500,
      "rewardBonusIds": ["riff-raisers:bonus-groove-streak"], "isRepeatable": false, "tags": ["chapter-1","main"] } },

  { "$schema": "arcadeforge.v1", "kind": "ChallengeDefinition", "id": "riff-raisers:challenge-cure-100-zombies", "gameId": null, "version": 1, "name": "Cure 100",
    "data": { "scope": ["riff-raisers"], "description": "Cure 100 zombies across any run.",
      "steps": [ { "id": "s1", "type": "eventCount", "eventKey": "zombieCured", "count": 100, "description": "Cure 100 zombies.",
        "predicate": { "anyTrackOk": true } } ],
      "rewardBonusIds": ["riff-raisers:bonus-groove-streak"], "rewardXp": 1000, "expiresAt": null } },

  { "$schema": "arcadeforge.v1", "kind": "CampaignDefinition", "id": "riff-raisers:campaign-the-encore", "gameId": "riff-raisers", "version": 1, "name": "The Encore",
    "data": { "name": "The Encore", "description": "Restore harmony to one wasteland mall, one cure at a time.",
      "chapters": [
        { "id": "chap1", "title": "Curtain Up",
          "narrativeText": "Static crackles from the dead mall PA. The infected sway in dim light. Time to play.",
          "triggerCondition": { "kind": "mapEntered", "value": "riff-raisers:map-dead-mall" },
          "mapId": "riff-raisers:map-dead-mall", "scalingRubricId": "riff-raisers:scaling-default", "perPlayerInCoop": true } ] } },

  { "$schema": "arcadeforge.v1", "kind": "HudDefinition", "id": "riff-raisers:hud-main", "gameId": "riff-raisers", "version": 1, "name": "Main HUD",
    "data": { "canvasResolution": { "width": 1920, "height": 1080 },
      "widgets": [
        { "widgetKind": "Health", "anchor": "topLeft", "offset": { "x": 20, "y": 20 }, "size": { "width": 300, "height": 32 }, "configJson": { "statId": "riff-raisers:stat-hp" } },
        { "widgetKind": "Resource", "anchor": "topLeft", "offset": { "x": 20, "y": 60 }, "size": { "width": 300, "height": 24 }, "configJson": { "statId": "riff-raisers:stat-mana" } },
        { "widgetKind": "Hotbar", "anchor": "bottomCenter", "offset": { "x": 0, "y": 40 }, "size": { "width": 600, "height": 64 }, "configJson": { "slots": 4 } },
        { "widgetKind": "QuestLog", "anchor": "topRight", "offset": { "x": -20, "y": 20 }, "size": { "width": 320, "height": 200 },
          "visibilityCondition": "hasQuest:riff-raisers:quest-revive-the-band" },
        { "widgetKind": "Minimap", "anchor": "bottomRight", "offset": { "x": -20, "y": -20 }, "size": { "width": 240, "height": 240 } } ],
      "xExtensions": { "rhythmTrack": { "anchor": "bottomCenter", "offset": { "x": 0, "y": 140 }, "size": { "width": 800, "height": 120 },
        "config": { "lanes": 4, "noteSpeed": 800 } } } } },

  { "$schema": "arcadeforge.v1", "kind": "InputProfile", "id": "riff-raisers:input-keyboard", "gameId": "riff-raisers", "version": 1, "name": "Keyboard + Mouse Default",
    "data": { "deviceKind": "keyboardMouse", "actionMap": "Player",
      "bindings": [
        { "action": "Move", "path": "", "groups": "Keyboard&Mouse", "isComposite": true, "compositeName": "2DVector",
          "compositeParts": [
            { "name": "up", "path": "<Keyboard>/w" }, { "name": "down", "path": "<Keyboard>/s" },
            { "name": "left", "path": "<Keyboard>/a" }, { "name": "right", "path": "<Keyboard>/d" } ] },
        { "action": "AttackPrimary", "path": "<Mouse>/leftButton", "groups": "Keyboard&Mouse" },
        { "action": "Skill1", "path": "<Keyboard>/1", "groups": "Keyboard&Mouse" },
        { "action": "Skill2", "path": "<Keyboard>/2", "groups": "Keyboard&Mouse" },
        { "action": "Skill3", "path": "<Keyboard>/3", "groups": "Keyboard&Mouse" },
        { "action": "Interact", "path": "<Keyboard>/e", "groups": "Keyboard&Mouse" },
        { "action": "OpenMap", "path": "<Keyboard>/m", "groups": "Keyboard&Mouse" },
        { "action": "Sprint", "path": "<Keyboard>/leftShift", "groups": "Keyboard&Mouse" } ] } }
];

// ============================================================================
// DATA LAYER — pure functions + plain objects. No DOM, no canvas, no fetch.
// ============================================================================

// ---- Registry --------------------------------------------------------------
const Registry = (() => {
  const byId = new Map();
  const byKind = new Map();
  const warn = (msg) => { console.warn('[Registry]', msg); ViewWarn?.(msg); };

  function load(envelopes) {
    for (const env of envelopes) {
      if (byId.has(env.id)) { warn(`duplicate id ${env.id}`); continue; }
      byId.set(env.id, env);
      if (!byKind.has(env.kind)) byKind.set(env.kind, []);
      byKind.get(env.kind).push(env);
    }
  }

  function get(id) {
    if (!id) return null;
    const env = byId.get(id);
    if (!env) warn(`dangling ref: ${id}`);
    return env || null;
  }

  function getKind(kind) { return byKind.get(kind) || []; }

  return { load, get, getKind };
})();

// ---- EventBus --------------------------------------------------------------
const EventBus = (() => {
  const listeners = new Map();
  function on(kind, fn) {
    if (!listeners.has(kind)) listeners.set(kind, []);
    listeners.get(kind).push(fn);
  }
  function emit(kind, payload) {
    const ls = listeners.get(kind);
    if (!ls) return;
    for (const fn of ls) { try { fn(payload); } catch (e) { console.error(e); } }
  }
  return { on, emit };
})();

// ---- RandomRange -----------------------------------------------------------
const RandomRange = {
  roll(rangeId) {
    const env = Registry.get(rangeId);
    if (!env) return 0;
    const d = env.data;
    if (d.distribution === 'gaussian') {
      // Box-Muller. Mean = (min+max)/2, clamp to [min,max].
      const u1 = Math.random(), u2 = Math.random();
      const z = Math.sqrt(-2 * Math.log(u1)) * Math.cos(2 * Math.PI * u2);
      const mean = (d.min + d.max) / 2;
      const v = mean + z * (d.gaussianSigma || 1);
      return Math.max(d.min, Math.min(d.max, Math.round(v)));
    }
    // uniform fallback (weighted not used by demo)
    return Math.round(d.min + Math.random() * (d.max - d.min));
  }
};

// ---- DamageResolver --------------------------------------------------------
const DamageResolver = {
  multiplier(damageTypeId, armorTypeId) {
    const dt = Registry.get(damageTypeId);
    if (!dt) return 1;
    const m = dt.data.matrix || {};
    return Object.prototype.hasOwnProperty.call(m, armorTypeId) ? m[armorTypeId] : 1;
  },
  resolve(skillEnv, target) {
    const dmg = skillEnv.data.damage;
    if (!dmg) return 0;
    const armor = target.armorTypeId || null;
    const mult = this.multiplier(dmg.damageTypeId, armor);
    return Math.round(dmg.amount * mult);
  }
};

// ---- ConditionEvaluator ----------------------------------------------------
// Predicates seen in envelopes: "questActive:<id>", "hasQuest:<id>",
// (others future). Evaluated against a GameState snapshot.
const ConditionEvaluator = {
  evaluate(condStr, state) {
    if (!condStr) return true;
    const [head, ...rest] = condStr.split(':');
    const arg = rest.join(':');
    switch (head) {
      case 'questActive':
      case 'hasQuest':
        return !!state.activeQuests[arg];
      case 'questCompleted':
        return state.completedQuests.has(arg);
      default:
        console.warn('[ConditionEvaluator] unknown predicate', condStr);
        return false;
    }
  }
};

// ---- LootRoller ------------------------------------------------------------
const LootRoller = {
  roll(tableId, state) {
    const env = Registry.get(tableId);
    if (!env) return [];
    const d = env.data;
    const rolls = Math.floor(d.rolls.min + Math.random() * (d.rolls.max - d.rolls.min + 1));
    const drops = [];
    for (let i = 0; i < rolls; i++) {
      const eligible = d.entries.filter(e =>
        (e.conditions || []).every(c => ConditionEvaluator.evaluate(c, state))
      );
      const total = eligible.reduce((s, e) => s + e.weight, 0);
      if (total <= 0) continue;
      let r = Math.random() * total;
      for (const e of eligible) {
        r -= e.weight;
        if (r <= 0) {
          const qty = Math.floor((e.minQty ?? 1) + Math.random() * ((e.maxQty ?? 1) - (e.minQty ?? 1) + 1));
          drops.push({ itemRef: e.itemRef, qty });
          break;
        }
      }
    }
    return drops;
  }
};

// ---- QuestEvaluator --------------------------------------------------------
// Walks QuestDefinition.steps. step.type → event mapping:
//   talkTo  → 'dialogueClosed' with payload.entityId
//   kill    → 'zombieCured'    with payload.entityId
//   reach   → 'poiEntered'     with payload.poiId
// (custom would use customEventKey — not exercised in demo)
const QuestEvaluator = {
  init(state) {
    EventBus.on('questAccepted', ({ questId }) => this.accept(state, questId));
    EventBus.on('dialogueClosed', (p) => this.tickByType(state, 'talkTo', p.entityId));
    EventBus.on('zombieCured',    (p) => this.tickByType(state, 'kill', p.entityId));
    EventBus.on('poiEntered',     (p) => this.tickByType(state, 'reach', p.poiId));
  },

  accept(state, questId) {
    if (state.activeQuests[questId] || state.completedQuests.has(questId)) return;
    const env = Registry.get(questId);
    if (!env) return;
    const first = env.data.steps[0];
    state.activeQuests[questId] = {
      currentStepIds: [first.id],
      stepCounts: { [first.id]: 0 }
    };
    EventBus.emit('questUpdated', { questId });
  },

  tickByType(state, type, targetId) {
    for (const qid of Object.keys(state.activeQuests)) {
      const env = Registry.get(qid);
      if (!env) continue;
      const prog = state.activeQuests[qid];
      for (const sid of [...prog.currentStepIds]) {
        const step = env.data.steps.find(s => s.id === sid);
        if (!step || step.type !== type) continue;
        if (step.targetId !== targetId) continue;
        prog.stepCounts[sid] = (prog.stepCounts[sid] || 0) + 1;
        if (prog.stepCounts[sid] >= (step.count || 1)) {
          this.advanceStep(state, qid, sid);
        }
        EventBus.emit('questUpdated', { questId: qid });
      }
    }
  },

  advanceStep(state, questId, stepId) {
    const env = Registry.get(questId);
    const prog = state.activeQuests[questId];
    const step = env.data.steps.find(s => s.id === stepId);
    prog.currentStepIds = prog.currentStepIds.filter(s => s !== stepId);
    const nexts = step.nextStepIds || [];
    if (nexts.length === 0) {
      // Terminal — quest complete.
      this.complete(state, questId);
    } else {
      for (const n of nexts) {
        prog.currentStepIds.push(n);
        prog.stepCounts[n] = 0;
      }
    }
  },

  complete(state, questId) {
    const env = Registry.get(questId);
    const d = env.data;
    delete state.activeQuests[questId];
    state.completedQuests.add(questId);
    const drops = d.rewardLootTableId ? LootRoller.roll(d.rewardLootTableId, state) : [];
    for (const drop of drops) {
      state.inventory[drop.itemRef] = (state.inventory[drop.itemRef] || 0) + drop.qty;
    }
    state.xp += d.rewardXp || 0;
    for (const bid of d.rewardBonusIds || []) {
      applyBonus(state, bid);
    }
    EventBus.emit('questCompleted', { questId, drops });
  }
};

// ---- BonusApplier ----------------------------------------------------------
function applyBonus(state, bonusId) {
  const env = Registry.get(bonusId);
  if (!env) return;
  const d = env.data;
  const expiresAt = (d.duration > 0) ? (state.gameTime + d.duration) : Infinity;
  state.buffs.push({ bonusId, expiresAt, effects: d.effects });
  EventBus.emit('bonusApplied', { bonusId });
}

// ---- ProgressStore (localStorage) -----------------------------------------
const ProgressStore = (() => {
  const KEY = 'riff-raisers/progress/v1';
  function load() {
    try {
      const raw = localStorage.getItem(KEY);
      if (!raw) return null;
      return JSON.parse(raw);
    } catch (e) { return null; }
  }
  function save(state) {
    try {
      const snap = {
        completedQuests: Array.from(state.completedQuests),
        completedChapters: Array.from(state.completedChapters),
        inventory: state.inventory,
        xp: state.xp,
        challengeCounters: state.challengeCounters
      };
      localStorage.setItem(KEY, JSON.stringify(snap));
    } catch (e) { console.warn('[ProgressStore] save failed', e); }
  }
  function clear() { localStorage.removeItem(KEY); }
  return { load, save, clear };
})();

// ============================================================================
// VIEW LAYER — DOM, Canvas, input, audio.
// ============================================================================

// ---- forward declaration so Registry.load can surface warnings to the UI ----
let ViewWarn = null;

// ---- InputBindings ---------------------------------------------------------
// Reads InputProfile.bindings and produces:
//   actions: { Move:{up,down,left,right}, Skill1:'1', Interact:'e', ... }
//   pressed: live map of action → boolean
const InputBindings = (() => {
  let actions = {};
  const pressed = {};
  // Just-pressed pulses (consumed once).
  const justPressed = new Set();

  function keyFromPath(path) {
    // "<Keyboard>/w" → "w", "<Keyboard>/leftShift" → "shift"
    const m = path.match(/^<Keyboard>\/(.+)$/);
    if (!m) return null;
    const k = m[1].toLowerCase();
    if (k === 'leftshift' || k === 'rightshift') return 'shift';
    if (k === 'space') return ' ';
    return k;
  }

  function build(inputProfile) {
    for (const b of inputProfile.data.bindings) {
      if (b.isComposite) {
        const parts = {};
        for (const cp of b.compositeParts) {
          const k = keyFromPath(cp.path);
          if (k) parts[cp.name] = k;
        }
        actions[b.action] = parts;
      } else {
        const k = keyFromPath(b.path);
        if (k) actions[b.action] = k;
        else if (b.path === '<Mouse>/leftButton') actions[b.action] = '__mouse_left';
      }
    }
    // AMBIGUITY: AttackPrimary binds to mouse-left, but the rhythm loop also
    // accepts Space so a keyboard-only setup still works.
    document.addEventListener('keydown', (e) => {
      const k = e.key.toLowerCase();
      if (!pressed[k]) justPressed.add(k);
      pressed[k] = true;
      // Space → AttackPrimary fallback.
      if (k === ' ') {
        if (!pressed.__mouse_left) justPressed.add('__mouse_left');
        pressed.__mouse_left = true;
      }
      if ('wasdef123m'.includes(k) || k === ' ' || k === 'shift') e.preventDefault();
    });
    document.addEventListener('keyup', (e) => {
      const k = e.key.toLowerCase();
      pressed[k] = false;
      if (k === ' ') pressed.__mouse_left = false;
    });
    document.addEventListener('mousedown', (e) => {
      if (e.button === 0) {
        if (!pressed.__mouse_left) justPressed.add('__mouse_left');
        pressed.__mouse_left = true;
      }
    });
    document.addEventListener('mouseup', (e) => {
      if (e.button === 0) pressed.__mouse_left = false;
    });
  }

  function isDown(action) {
    const k = actions[action];
    if (!k) return false;
    if (typeof k === 'string') return !!pressed[k];
    return false;
  }

  function moveVector() {
    const m = actions['Move'];
    if (!m) return { x: 0, y: 0 };
    let dx = 0, dy = 0;
    if (pressed[m.up]) dy -= 1;
    if (pressed[m.down]) dy += 1;
    if (pressed[m.left]) dx -= 1;
    if (pressed[m.right]) dx += 1;
    const len = Math.hypot(dx, dy);
    return len ? { x: dx / len, y: dy / len } : { x: 0, y: 0 };
  }

  function consumeJustPressed(action) {
    const k = actions[action];
    if (!k || typeof k !== 'string') return false;
    if (justPressed.has(k)) { justPressed.delete(k); return true; }
    return false;
  }

  function frameEnd() { justPressed.clear(); }

  return { build, isDown, moveVector, consumeJustPressed, frameEnd };
})();

// ---- AudioEngine -----------------------------------------------------------
// Minimal WebAudio: scheduled beeps for rhythm + cure SFX. No assets.
const AudioEngine = (() => {
  let ctx = null;
  function ensure() {
    if (!ctx) ctx = new (window.AudioContext || window.webkitAudioContext)();
    if (ctx.state === 'suspended') ctx.resume();
    return ctx;
  }
  function tone(freq, dur, type = 'square', gain = 0.15, at = 0) {
    ensure();
    const t0 = ctx.currentTime + at;
    const osc = ctx.createOscillator();
    const g = ctx.createGain();
    osc.type = type; osc.frequency.value = freq;
    g.gain.setValueAtTime(0, t0);
    g.gain.linearRampToValueAtTime(gain, t0 + 0.005);
    g.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
    osc.connect(g).connect(ctx.destination);
    osc.start(t0); osc.stop(t0 + dur + 0.02);
  }
  return {
    noteHit(quality) { tone(quality === 'Perfect' ? 880 : quality === 'Good' ? 660 : 220, 0.08); },
    skillFire(track) {
      const f = track === 'bass-rumble' ? 110 : track === 'treble-blast' ? 660 : 440;
      tone(f, 0.4, 'sawtooth', 0.18);
    },
    cure() { tone(523, 0.12); tone(659, 0.12, 'square', 0.12, 0.08); tone(784, 0.18, 'square', 0.10, 0.16); },
    streak() { tone(988, 0.2, 'triangle', 0.18); }
  };
})();

// ---- RhythmPanel -----------------------------------------------------------
// Each beat = 0.5s (120 BPM). Pattern "1-1-2-1" → 4 notes 1 beat apart, lanes
// 1,1,2,1. "hold-N" → single sustained note for N beats (single hit window
// at start). Hit window: ±0.05s Perfect, ±0.15s Good.
const RhythmPanel = (() => {
  const BPM = 120;
  const SPB = 60 / BPM; // 0.5s
  const LEAD_S = 2.0;

  let active = null; // { skillId, notes:[{time, lane, hit}], started, panelGeom, perfectStreak }

  function parsePattern(patternStr) {
    if (!patternStr) return [{ time: LEAD_S, lane: 1 }];
    if (patternStr.startsWith('hold-')) {
      const n = parseInt(patternStr.slice(5), 10) || 4;
      return [{ time: LEAD_S, lane: 1, hold: n * SPB }];
    }
    const tokens = patternStr.split('-').map(s => parseInt(s, 10));
    return tokens.map((lane, i) => ({ time: LEAD_S + i * SPB, lane, hit: null }));
  }

  function open(skillEnv, panelGeom) {
    active = {
      skillId: skillEnv.id,
      skillEnv,
      notes: parsePattern(skillEnv.data.xExtensions?.rhythmPattern),
      started: performance.now() / 1000,
      panelGeom,
      perfectStreak: 0,
      hitsPerfect: 0,
      hitsTotal: 0,
      done: false
    };
  }

  function isOpen() { return !!active; }

  function tryHit() {
    if (!active) return;
    const now = performance.now() / 1000;
    const t = now - active.started;
    // Find nearest unhit note within ±0.15s.
    let best = null, bestDt = Infinity;
    for (const n of active.notes) {
      if (n.hit) continue;
      const dt = Math.abs(t - n.time);
      if (dt < bestDt) { bestDt = dt; best = n; }
    }
    if (!best || bestDt > 0.15) { AudioEngine.noteHit('Miss'); active.perfectStreak = 0; return; }
    const quality = bestDt < 0.05 ? 'Perfect' : 'Good';
    best.hit = quality;
    active.hitsTotal++;
    if (quality === 'Perfect') {
      active.hitsPerfect++;
      active.perfectStreak++;
      if (active.perfectStreak === 5) {
        EventBus.emit('streak5', { skillId: active.skillId });
        AudioEngine.streak();
      }
    } else {
      active.perfectStreak = 0;
    }
    AudioEngine.noteHit(quality);
  }

  function update(state) {
    if (!active) return;
    const now = performance.now() / 1000;
    const t = now - active.started;
    // Auto-miss notes past the window.
    for (const n of active.notes) {
      if (!n.hit && t > n.time + 0.15) { n.hit = 'Miss'; active.perfectStreak = 0; }
    }
    const last = active.notes[active.notes.length - 1];
    if (!active.done && t > last.time + 0.25) {
      active.done = true;
      fireSkill(state, active);
      active = null;
    }
  }

  function fireSkill(state, run) {
    const skill = run.skillEnv.data;
    // Spend cost.
    if (skill.cost) state.mana = Math.max(0, state.mana - skill.cost.amount);
    AudioEngine.skillFire(run.skillEnv.data.xExtensions?.track);

    // Resolve damage.
    if (skill.damage) {
      const targets = state.entities.filter(e => e.alive && Registry.get(e.defId)?.data.faction === 'hostile');
      const struck = targets.filter(t => skillHits(state.player, t, skill));
      const perfectBonus = run.hitsTotal > 0 ? (run.hitsPerfect / run.hitsTotal) : 0;
      const dmgMult = 1 + perfectBonus * 0.5; // up to +50% for all-perfect
      for (const t of struck) {
        const baseDmg = DamageResolver.resolve(run.skillEnv, t);
        const dealt = Math.round(baseDmg * dmgMult);
        t.hp -= dealt;
        t.flashUntil = state.gameTime + 0.25;
        if (t.hp <= 0) {
          t.alive = false;
          AudioEngine.cure();
          EventBus.emit('zombieCured', { entityId: t.defId, trackUsed: skill.xExtensions?.track, perfectCount: run.hitsPerfect });
          // Drop loot.
          const defLoot = Registry.get(t.defId)?.data.lootTableId;
          if (defLoot) {
            const drops = LootRoller.roll(defLoot, state);
            for (const d of drops) state.inventory[d.itemRef] = (state.inventory[d.itemRef] || 0) + d.qty;
          }
        }
      }
    }
    // Shielding skill.
    if (skill.shielding) {
      state.absorb = Math.max(state.absorb || 0, skill.shielding.absorbAmount);
      state.absorbUntil = state.gameTime + (skill.shielding.duration || 5);
    }
  }

  function skillHits(player, target, skill) {
    const dx = target.x - player.x, dy = target.y - player.y;
    if (skill.damage.shape === 'area') {
      const r = skill.damage.shapeParams.radius;
      return (dx * dx + dy * dy) <= r * r;
    }
    if (skill.damage.shape === 'linear') {
      const len = skill.damage.shapeParams.length, w = skill.damage.shapeParams.width / 2;
      // Project (dx,dy) onto facing.
      const fx = player.facing.x, fy = player.facing.y;
      const along = dx * fx + dy * fy;
      const perp = Math.abs(-dx * fy + dy * fx);
      return along >= 0 && along <= len && perp <= w;
    }
    if (skill.damage.shape === 'single') {
      return (dx * dx + dy * dy) <= 1;
    }
    return false;
  }

  function draw(ctx, hud) {
    if (!active) return;
    const { x, y, w, h } = active.panelGeom;
    const now = performance.now() / 1000;
    const t = now - active.started;
    // Tune fall so notes traverse the panel height across the LEAD_S window.
    // HudDef's noteSpeed (px/s in 1920x1080 design space) is informational —
    // we scale to actual panel pixels so notes remain visible regardless of
    // canvas size. AMBIGUITY: literal noteSpeed isn't used.
    const lanes = hud.data.xExtensions?.rhythmTrack?.config?.lanes ?? 4;
    const fallPxPerSec = Math.max(20, (h - 30) / LEAD_S);

    // Panel background.
    ctx.fillStyle = 'rgba(20,20,30,0.92)';
    ctx.fillRect(x, y, w, h);
    ctx.strokeStyle = '#FFC847'; ctx.lineWidth = 2;
    ctx.strokeRect(x, y, w, h);

    // Lane separators.
    const laneW = w / lanes;
    ctx.strokeStyle = '#333'; ctx.lineWidth = 1;
    for (let i = 1; i < lanes; i++) {
      ctx.beginPath(); ctx.moveTo(x + laneW * i, y); ctx.lineTo(x + laneW * i, y + h); ctx.stroke();
    }
    // Hit line near bottom.
    const hitY = y + h - 20;
    ctx.strokeStyle = '#FFC847'; ctx.lineWidth = 3;
    ctx.beginPath(); ctx.moveTo(x, hitY); ctx.lineTo(x + w, hitY); ctx.stroke();

    // Notes.
    for (const n of active.notes) {
      const noteY = hitY - (n.time - t) * fallPxPerSec;
      if (noteY < y - 10 || noteY > y + h + 10) continue;
      const laneIdx = Math.max(0, Math.min(lanes - 1, (n.lane || 1) - 1));
      const cx = x + laneW * (laneIdx + 0.5);
      ctx.fillStyle = n.hit === 'Perfect' ? '#7CFC7C' : n.hit === 'Good' ? '#FFD060' : n.hit === 'Miss' ? '#888' : '#3E8EE0';
      ctx.beginPath(); ctx.arc(cx, noteY, 14, 0, Math.PI * 2); ctx.fill();
    }

    // Header.
    ctx.fillStyle = '#eee'; ctx.font = '14px system-ui';
    ctx.textAlign = 'left'; ctx.textBaseline = 'top';
    ctx.fillText(`${active.skillEnv.data.displayName} — Space / LMB to hit`, x + 8, y + 6);
    ctx.fillText(`Perfect: ${active.hitsPerfect}  Streak: ${active.perfectStreak}`, x + 8, y + 22);
  }

  return { open, isOpen, tryHit, update, draw };
})();

// ---- WorldBuilder / EntitySpawner -----------------------------------------
const WorldBuilder = {
  build(mapId, placementId) {
    const map = Registry.get(mapId);
    const placement = placementId ? Registry.get(placementId) : null;
    const entities = [];
    const buildings = [];
    let nextEntityIid = 1;

    for (const poi of map.data.pois) {
      const spawnTag = (poi.tags || []).find(t => t.startsWith('spawn:'));
      if (!spawnTag) continue;
      const entityDefId = spawnTag.slice('spawn:'.length);
      const defEnv = Registry.get(entityDefId);
      if (!defEnv) continue;
      const hpRangeId = defEnv.data.xExtensions?.hpRangeId;
      const maxHp = hpRangeId ? RandomRange.roll(hpRangeId) : 100;
      entities.push({
        iid: nextEntityIid++,
        defId: entityDefId,
        x: poi.x, y: poi.y,
        hp: maxHp, maxHp,
        alive: true,
        armorTypeId: defEnv.data.xExtensions?.armorTypeId || null,
        faction: defEnv.data.faction,
        aiState: 'idle',
        attackCooldown: 0,
        flashUntil: 0,
        spawnPoiId: poi.id,
        anchorX: poi.x, anchorY: poi.y
      });
    }

    if (placement) {
      for (const p of placement.data.placements) {
        const env = Registry.get(p.buildingId);
        if (!env) continue;
        buildings.push({
          defId: p.buildingId,
          x: p.x, y: p.z, // map's "z" is the floor-plane Y in 2D
          w: env.data.footprint.width,
          h: env.data.footprint.depth
        });
      }
    }

    return { map, entities, buildings };
  }
};

// ---- Renderer --------------------------------------------------------------
const Renderer = (() => {
  const canvas = document.getElementById('stage');
  const ctx = canvas.getContext('2d');
  const TILE_PX = 100;       // 4×4 map = 400×400 play area
  const PLAY_X = 80, PLAY_Y = 80;
  const HUD_DESIGN = { w: 1920, h: 1080 };
  const HUD_SCALE = canvas.width / HUD_DESIGN.w;

  function worldToScreen(wx, wy) {
    return { x: PLAY_X + wx * TILE_PX, y: PLAY_Y + wy * TILE_PX };
  }

  function tileColor(t) {
    switch (t) {
      case 'wall':     return '#2a2018';
      case 'water':    return '#1a3a5a';
      case 'lava':     return '#5a1a1a';
      case 'void':     return '#000';
      case 'door':     return '#604030';
      case 'stairsUp': return '#444';
      case 'stairsDown': return '#222';
      case 'floor':
      default:         return '#3a3025';
    }
  }

  function drawMap(map) {
    const { width, height, tiles } = map.data;
    for (let y = 0; y < height; y++) {
      for (let x = 0; x < width; x++) {
        const t = tiles[y * width + x];
        const s = worldToScreen(x, y);
        ctx.fillStyle = tileColor(t.t);
        ctx.fillRect(s.x, s.y, TILE_PX, TILE_PX);
        ctx.strokeStyle = '#222';
        ctx.strokeRect(s.x, s.y, TILE_PX, TILE_PX);
      }
    }
    // POI markers.
    for (const poi of map.data.pois) {
      const s = worldToScreen(poi.x, poi.y);
      if (poi.id === 'stage-center') {
        ctx.strokeStyle = '#FFC847';
        ctx.lineWidth = 2;
        ctx.beginPath(); ctx.arc(s.x, s.y, (poi.triggerRadius || 1) * TILE_PX, 0, Math.PI * 2); ctx.stroke();
      }
    }
  }

  function drawBuildings(buildings) {
    for (const b of buildings) {
      const s = worldToScreen(b.x - b.w / 2, b.y - b.h / 2);
      ctx.fillStyle = '#665038';
      ctx.fillRect(s.x, s.y, b.w * TILE_PX, b.h * TILE_PX);
      ctx.strokeStyle = '#FFC847'; ctx.lineWidth = 2;
      ctx.strokeRect(s.x, s.y, b.w * TILE_PX, b.h * TILE_PX);
      ctx.fillStyle = '#eee'; ctx.font = '12px system-ui'; ctx.textAlign = 'center';
      ctx.fillText('AMP', s.x + b.w * TILE_PX / 2, s.y + b.h * TILE_PX / 2 + 4);
    }
  }

  function drawEntities(entities, state) {
    for (const e of entities) {
      if (!e.alive) continue;
      const s = worldToScreen(e.x, e.y);
      const def = Registry.get(e.defId);
      let color = '#888';
      if (def?.data.faction === 'friendly') color = '#7CFC7C';
      else if (def?.data.tags?.includes('treble-responsive')) color = '#E03E3E';
      else if (def?.data.tags?.includes('bass-responsive')) color = '#A040C0';
      if (e.flashUntil && state.gameTime < e.flashUntil) color = '#fff';
      ctx.fillStyle = color;
      ctx.beginPath(); ctx.arc(s.x, s.y, 18, 0, Math.PI * 2); ctx.fill();
      ctx.strokeStyle = '#000'; ctx.lineWidth = 2;
      ctx.stroke();
      // Label.
      ctx.fillStyle = '#eee'; ctx.font = '11px system-ui'; ctx.textAlign = 'center';
      ctx.fillText(def?.data.displayName ?? e.defId, s.x, s.y - 24);
      // HP bar.
      const pct = Math.max(0, e.hp / e.maxHp);
      ctx.fillStyle = '#400'; ctx.fillRect(s.x - 18, s.y + 22, 36, 4);
      ctx.fillStyle = '#E03E3E'; ctx.fillRect(s.x - 18, s.y + 22, 36 * pct, 4);
    }
  }

  function drawPlayer(p, state) {
    const s = worldToScreen(p.x, p.y);
    // Body.
    ctx.fillStyle = '#FFC847';
    ctx.beginPath(); ctx.arc(s.x, s.y, 18, 0, Math.PI * 2); ctx.fill();
    ctx.strokeStyle = '#000'; ctx.lineWidth = 2; ctx.stroke();
    // Facing indicator.
    ctx.strokeStyle = '#fff'; ctx.lineWidth = 3;
    ctx.beginPath();
    ctx.moveTo(s.x, s.y);
    ctx.lineTo(s.x + p.facing.x * 26, s.y + p.facing.y * 26);
    ctx.stroke();
    // Absorb shield.
    if (state.absorbUntil > state.gameTime && (state.absorb || 0) > 0) {
      ctx.strokeStyle = 'rgba(62,142,224,0.6)'; ctx.lineWidth = 3;
      ctx.beginPath(); ctx.arc(s.x, s.y, 28, 0, Math.PI * 2); ctx.stroke();
    }
  }

  function widgetRect(w) {
    // Convention: top-side offsets push DOWN into screen; bottom-side offsets
    // push UP into screen. Horizontal: right-side offsets are typically
    // authored negative (-20 in HudDef = 20 inward from right edge).
    const r = HUD_DESIGN;
    let bx = 0, by = 0;
    if (w.anchor.startsWith('top'))    by = w.offset.y;
    if (w.anchor.startsWith('middle')) by = r.h / 2 - w.size.height / 2 + w.offset.y;
    if (w.anchor.startsWith('bottom')) by = r.h - w.size.height - w.offset.y;
    if (w.anchor.endsWith('Left'))     bx = w.offset.x;
    if (w.anchor.endsWith('Center'))   bx = r.w / 2 - w.size.width / 2 + w.offset.x;
    if (w.anchor.endsWith('Right'))    bx = r.w - w.size.width + w.offset.x;
    return {
      x: bx * HUD_SCALE,
      y: by * HUD_SCALE,
      w: w.size.width * HUD_SCALE,
      h: w.size.height * HUD_SCALE
    };
  }

  function drawHud(hud, state) {
    for (const w of hud.data.widgets) {
      if (w.visibilityCondition) {
        const [head, ...rest] = w.visibilityCondition.split(':');
        const arg = rest.join(':');
        if (head === 'hasQuest' && !state.activeQuests[arg] && !state.completedQuests.has(arg)) continue;
      }
      const r = widgetRect(w);
      switch (w.widgetKind) {
        case 'Health': {
          const stat = Registry.get(w.configJson?.statId);
          const max = stat?.data.max ?? 100;
          drawBar(r, state.hp / max, stat?.data.uiColor || '#E03E3E', `HP ${Math.round(state.hp)}/${max}`);
          break;
        }
        case 'Resource': {
          const stat = Registry.get(w.configJson?.statId);
          const max = stat?.data.max ?? 100;
          drawBar(r, state.mana / max, stat?.data.uiColor || '#3E8EE0', `RES ${Math.round(state.mana)}/${max}`);
          break;
        }
        case 'Hotbar': {
          drawHotbar(r, state);
          break;
        }
        case 'QuestLog': {
          drawQuestLog(r, state);
          break;
        }
        case 'Minimap': {
          drawMinimap(r, state);
          break;
        }
      }
    }
  }

  function drawBar(r, pct, color, label) {
    ctx.fillStyle = 'rgba(0,0,0,0.55)';
    ctx.fillRect(r.x, r.y, r.w, r.h);
    ctx.fillStyle = color;
    ctx.fillRect(r.x, r.y, r.w * Math.max(0, Math.min(1, pct)), r.h);
    ctx.strokeStyle = '#000'; ctx.lineWidth = 1;
    ctx.strokeRect(r.x, r.y, r.w, r.h);
    ctx.fillStyle = '#fff'; ctx.font = '13px system-ui';
    ctx.textAlign = 'left'; ctx.textBaseline = 'middle';
    ctx.fillText(label, r.x + 8, r.y + r.h / 2);
  }

  function drawHotbar(r, state) {
    const slots = state.hotbar; // array of skillEnv | null
    const slotW = r.w / slots.length;
    for (let i = 0; i < slots.length; i++) {
      const x = r.x + slotW * i;
      ctx.fillStyle = 'rgba(0,0,0,0.55)';
      ctx.fillRect(x + 2, r.y, slotW - 4, r.h);
      ctx.strokeStyle = '#444'; ctx.strokeRect(x + 2, r.y, slotW - 4, r.h);
      const sk = slots[i];
      if (sk) {
        ctx.fillStyle = '#FFC847'; ctx.font = '12px system-ui';
        ctx.textAlign = 'center'; ctx.textBaseline = 'top';
        ctx.fillText(sk.data.displayName, x + slotW / 2, r.y + 6);
        const cd = state.cooldowns[sk.id] || 0;
        if (cd > 0) {
          ctx.fillStyle = 'rgba(0,0,0,0.55)';
          ctx.fillRect(x + 2, r.y, slotW - 4, r.h * Math.min(1, cd / (sk.data.cooldown || 1)));
        }
        ctx.fillStyle = '#aaa'; ctx.fillText(`[${i + 1}]`, x + slotW / 2, r.y + r.h - 18);
      } else {
        ctx.fillStyle = '#444'; ctx.font = '12px system-ui';
        ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
        ctx.fillText(`[${i + 1}]`, x + slotW / 2, r.y + r.h / 2);
      }
    }
  }

  function drawQuestLog(r, state) {
    ctx.fillStyle = 'rgba(0,0,0,0.55)';
    ctx.fillRect(r.x, r.y, r.w, r.h);
    ctx.strokeStyle = '#444'; ctx.strokeRect(r.x, r.y, r.w, r.h);
    ctx.fillStyle = '#FFC847'; ctx.font = 'bold 13px system-ui';
    ctx.textAlign = 'left'; ctx.textBaseline = 'top';
    let y = r.y + 8;
    ctx.fillText('Quests', r.x + 10, y); y += 18;
    for (const qid of Object.keys(state.activeQuests)) {
      const env = Registry.get(qid);
      const prog = state.activeQuests[qid];
      ctx.fillStyle = '#fff'; ctx.font = '12px system-ui';
      ctx.fillText(env.data.name, r.x + 10, y); y += 16;
      ctx.fillStyle = '#bbb'; ctx.font = '11px system-ui';
      for (const sid of prog.currentStepIds) {
        const step = env.data.steps.find(s => s.id === sid);
        const have = prog.stepCounts[sid] || 0;
        ctx.fillText(`• ${step.description} (${have}/${step.count || 1})`, r.x + 14, y); y += 14;
      }
    }
  }

  function drawMinimap(r, state) {
    ctx.fillStyle = 'rgba(0,0,0,0.55)';
    ctx.fillRect(r.x, r.y, r.w, r.h);
    ctx.strokeStyle = '#444'; ctx.strokeRect(r.x, r.y, r.w, r.h);
    const m = state.map.data;
    const cell = Math.min(r.w / m.width, r.h / m.height);
    for (let yy = 0; yy < m.height; yy++) {
      for (let xx = 0; xx < m.width; xx++) {
        const t = m.tiles[yy * m.width + xx];
        ctx.fillStyle = t.t === 'wall' ? '#222' : '#554a30';
        ctx.fillRect(r.x + xx * cell, r.y + yy * cell, cell - 1, cell - 1);
      }
    }
    // Entities.
    for (const e of state.entities) {
      if (!e.alive) continue;
      const def = Registry.get(e.defId);
      ctx.fillStyle = def?.data.faction === 'friendly' ? '#7CFC7C' : '#E03E3E';
      ctx.fillRect(r.x + e.x * cell - 2, r.y + e.y * cell - 2, 4, 4);
    }
    ctx.fillStyle = '#FFC847';
    ctx.fillRect(r.x + state.player.x * cell - 3, r.y + state.player.y * cell - 3, 6, 6);
  }

  function rhythmPanelGeom(hud) {
    const tr = hud.data.xExtensions?.rhythmTrack;
    if (!tr) return { x: canvas.width / 2 - 400, y: canvas.height - 200, w: 800, h: 120 };
    return widgetRect({ anchor: tr.anchor, offset: tr.offset, size: tr.size });
  }

  function clear() {
    ctx.fillStyle = '#0a0a0a';
    ctx.fillRect(0, 0, canvas.width, canvas.height);
  }

  return { ctx, canvas, clear, drawMap, drawBuildings, drawEntities, drawPlayer, drawHud, rhythmPanelGeom, TILE_PX };
})();

// ---- Dialogue (DOM overlay) ------------------------------------------------
const DialogueOverlay = (() => {
  const root = document.getElementById('dialogue');
  const speakerEl = document.getElementById('dlg-speaker');
  const textEl = document.getElementById('dlg-text');
  const choicesEl = document.getElementById('dlg-choices');
  let current = null;

  function open(treeId, entityId, state) {
    const tree = Registry.get(treeId);
    if (!tree) return;
    current = { tree, entityId, nodeId: tree.data.rootNodeId };
    show(state);
    root.classList.remove('hidden');
  }

  function show(state) {
    const node = current.tree.data.nodes.find(n => n.id === current.nodeId);
    if (!node) { close(state); return; }
    const speakerEnv = Registry.get(node.speakerId);
    speakerEl.textContent = speakerEnv?.data.displayName || node.speakerId;
    textEl.textContent = node.text;
    choicesEl.innerHTML = '';
    (node.choices || []).forEach((c) => {
      const li = document.createElement('li');
      li.textContent = c.text;
      li.addEventListener('click', () => {
        if (c.sideEffectEvent) {
          EventBus.emit(c.sideEffectEvent, c.sideEffectPayload || {});
        }
        if (c.nextNodeId) {
          current.nodeId = c.nextNodeId;
          show(state);
        } else {
          close(state);
        }
      });
      choicesEl.appendChild(li);
    });
  }

  function close(state) {
    const entityId = current?.entityId;
    current = null;
    root.classList.add('hidden');
    if (entityId) EventBus.emit('dialogueClosed', { entityId });
  }

  function isOpen() { return !!current; }
  return { open, isOpen };
})();

// ---- Bootstrap -------------------------------------------------------------
const Bootstrap = (() => {
  let state;

  function init() {
    // Wire warning surface BEFORE loading envelopes.
    const warnEl = document.getElementById('warn');
    const warnLines = [];
    ViewWarn = (msg) => {
      warnLines.push(msg);
      warnEl.classList.remove('hidden');
      warnEl.textContent = warnLines.slice(-6).join('\n');
    };

    Registry.load(ENVELOPES_RAW);

    const inputProfile = Registry.getKind('InputProfile')[0];
    if (!inputProfile) throw new Error('No InputProfile loaded');
    InputBindings.build(inputProfile);

    const cls = Registry.get('riff-raisers:class-riffmancer');
    const hpStat = Registry.get('riff-raisers:stat-hp').data;
    const manaStat = Registry.get('riff-raisers:stat-mana').data;

    // Pick first chapter from campaign.
    const campaign = Registry.getKind('CampaignDefinition')[0];
    const chapter = campaign.data.chapters[0];
    const mapId = chapter.mapId;

    // Find PlacementDefinition for this map.
    const placement = Registry.getKind('PlacementDefinition').find(p => p.data.mapId === mapId);

    const world = WorldBuilder.build(mapId, placement?.id);

    // Hotbar from grantedSkills (level 1 view: only Power Chord granted at L1
    // in the envelope; we expose all 3 in this demo since the loop needs them).
    // AMBIGUITY: ClassDefinition.grantedSkills gates at level 3/5; for the
    // single-chapter prototype we surface all three immediately.
    const skills = cls.data.grantedSkills.map(g => Registry.get(g.skillId));
    const hotbar = [skills[0] || null, skills[1] || null, skills[2] || null, null];

    state = {
      gameTime: 0,
      player: { x: 0.5, y: 1.5, facing: { x: 1, y: 0 } },
      hp: cls.data.baseStats['riff-raisers:stat-hp'] ?? hpStat.default,
      mana: cls.data.baseStats['riff-raisers:stat-mana'] ?? manaStat.default,
      hpMax: hpStat.max,
      manaMax: manaStat.max,
      hpRegen: hpStat.regenPerSec || 0,
      manaRegen: manaStat.regenPerSec || 0,
      xp: 0,
      level: 1,
      map: world.map,
      entities: world.entities,
      buildings: world.buildings,
      hotbar,
      cooldowns: {}, // skillId → seconds remaining
      activeQuests: {},
      completedQuests: new Set(),
      completedChapters: new Set(),
      inventory: {},
      buffs: [],
      challengeCounters: {},
      chapterDef: chapter,
      campaignId: campaign.id,
      hud: Registry.getKind('HudDefinition')[0],
      mapId,
      absorb: 0,
      absorbUntil: 0,
      speedMult: 1,
      doneCard: false
    };

    // Restore persisted progress.
    const saved = ProgressStore.load();
    if (saved) {
      state.completedQuests = new Set(saved.completedQuests || []);
      state.completedChapters = new Set(saved.completedChapters || []);
      state.inventory = saved.inventory || {};
      state.xp = saved.xp || 0;
      state.challengeCounters = saved.challengeCounters || {};
    }

    QuestEvaluator.init(state);

    // Bonus → buff effect application (speedMult).
    EventBus.on('bonusApplied', ({ bonusId }) => {
      const env = Registry.get(bonusId);
      if (!env) return;
      for (const eff of env.data.effects) {
        if (eff.kind === 'speedBonus') {
          state.speedMult = 1 + (eff.isPercent ? eff.amount : eff.amount);
        }
      }
    });
    EventBus.on('streak5', () => applyBonus(state, 'riff-raisers:bonus-groove-streak'));

    // Challenge counter — cross-game challenge.
    EventBus.on('zombieCured', () => {
      state.challengeCounters['riff-raisers:challenge-cure-100-zombies'] =
        (state.challengeCounters['riff-raisers:challenge-cure-100-zombies'] || 0) + 1;
    });

    // Quest completion → end card.
    EventBus.on('questCompleted', ({ questId, drops }) => {
      if (questId !== 'riff-raisers:quest-revive-the-band') return;
      state.completedChapters.add(`${state.campaignId}:${state.chapterDef.id}`);
      ProgressStore.save(state);
      const endCard = document.getElementById('end-card');
      const endLoot = document.getElementById('end-loot');
      const lootLines = drops.map(d => `${Registry.get(d.itemRef)?.data.displayName || d.itemRef} x${d.qty}`).join(' · ');
      endLoot.textContent = drops.length ? `Loot: ${lootLines}` : '(no drops)';
      endCard.classList.remove('hidden');
      state.doneCard = true;
    });

    // Intro card (chapter narrativeText).
    document.getElementById('chapter-title').textContent = chapter.title;
    document.getElementById('chapter-text').textContent = chapter.narrativeText;
    document.getElementById('intro-start').addEventListener('click', () => {
      document.getElementById('intro-card').classList.add('hidden');
      AudioEngine.skillFire('bass-rumble'); // unlock audio on user gesture
      lastFrame = performance.now();
      requestAnimationFrame(tick);
    });
    document.getElementById('end-replay').addEventListener('click', () => {
      ProgressStore.clear();
      location.reload();
    });
  }

  // ---- Game loop ---------------------------------------------------------
  let lastFrame = 0;
  function tick(now) {
    const dt = Math.min(0.05, (now - lastFrame) / 1000);
    lastFrame = now;
    step(dt);
    draw();
    InputBindings.frameEnd();
    requestAnimationFrame(tick);
  }

  function step(dt) {
    state.gameTime += dt;

    // Buff expiry.
    const before = state.buffs.length;
    state.buffs = state.buffs.filter(b => b.expiresAt > state.gameTime);
    if (state.buffs.length !== before) state.speedMult = 1; // simple reset

    // Stat regen.
    state.hp = Math.min(state.hpMax, state.hp + state.hpRegen * dt);
    state.mana = Math.min(state.manaMax, state.mana + state.manaRegen * dt);
    // Mana extra-regen from buffs.
    for (const b of state.buffs) {
      for (const eff of b.effects) {
        if (eff.kind === 'statBonus' && eff.statId === 'riff-raisers:stat-mana' && !eff.isPercent) {
          state.mana = Math.min(state.manaMax, state.mana + eff.amount * dt);
        }
      }
    }

    // Cooldowns.
    for (const id of Object.keys(state.cooldowns)) {
      state.cooldowns[id] = Math.max(0, state.cooldowns[id] - dt);
    }

    // Rhythm panel takes over input when open.
    if (RhythmPanel.isOpen()) {
      if (InputBindings.consumeJustPressed('AttackPrimary')) {
        RhythmPanel.tryHit();
      }
      RhythmPanel.update(state);
      return;
    }

    if (DialogueOverlay.isOpen() || state.doneCard) return;

    // Player movement.
    const mv = InputBindings.moveVector();
    const speed = 3 * state.speedMult; // AMBIGUITY: no moveSpeed on Class
    if (mv.x !== 0 || mv.y !== 0) {
      state.player.x = clamp(state.player.x + mv.x * speed * dt, 0.2, state.map.data.width - 0.2);
      state.player.y = clamp(state.player.y + mv.y * speed * dt, 0.2, state.map.data.height - 0.2);
      state.player.facing.x = mv.x; state.player.facing.y = mv.y;
    }

    // Interact (E) → adjacent NPC dialogue.
    if (InputBindings.consumeJustPressed('Interact')) {
      const npc = nearestNPC(state, 1.4);
      if (npc) {
        const def = Registry.get(npc.defId);
        const tid = def?.data.dialogueTreeId;
        if (tid) DialogueOverlay.open(tid, npc.defId, state);
      }
    }

    // Skills 1/2/3.
    for (let i = 0; i < 3; i++) {
      if (InputBindings.consumeJustPressed(`Skill${i + 1}`)) {
        const skill = state.hotbar[i];
        if (!skill) continue;
        if ((state.cooldowns[skill.id] || 0) > 0) continue;
        if (state.mana < (skill.data.cost?.amount || 0)) continue;
        state.cooldowns[skill.id] = skill.data.cooldown || 0;
        RhythmPanel.open(skill, Renderer.rhythmPanelGeom(state.hud));
      }
    }

    // Enemy AI + contact damage.
    for (const e of state.entities) {
      if (!e.alive) continue;
      const def = Registry.get(e.defId);
      if (!def || def.data.faction !== 'hostile') continue;
      const dx = state.player.x - e.x, dy = state.player.y - e.y;
      const dist = Math.hypot(dx, dy);
      const cfg = def.data.behaviorConfig?.Aggressive;
      if (cfg && dist < (cfg.detectRange || 0)) {
        const sp = (cfg.speed || 2) * 0.25; // tame for 4×4 map
        e.x += (dx / (dist || 1)) * sp * dt;
        e.y += (dy / (dist || 1)) * sp * dt;
      } else if (def.data.behaviorConfig?.Patrol) {
        // Slow orbit around anchor.
        const r = def.data.behaviorConfig.Patrol.radius || 1;
        const ang = state.gameTime * 0.5 + e.iid;
        const tx = e.anchorX + Math.cos(ang) * Math.min(0.6, r * 0.15);
        const ty = e.anchorY + Math.sin(ang) * Math.min(0.6, r * 0.15);
        e.x += (tx - e.x) * 0.5 * dt;
        e.y += (ty - e.y) * 0.5 * dt;
      }
      e.attackCooldown = Math.max(0, e.attackCooldown - dt);
      if (dist < 0.5 && e.attackCooldown === 0) {
        // AMBIGUITY: behaviorConfig has no damage field. Hardcoded:
        const raw = def.data.tags?.includes('treble-responsive') ? 10 : 5;
        let dmg = raw;
        if (state.absorbUntil > state.gameTime && state.absorb > 0) {
          const soak = Math.min(state.absorb, dmg);
          state.absorb -= soak; dmg -= soak;
        }
        state.hp = Math.max(0, state.hp - dmg);
        e.attackCooldown = 1.0;
      }
    }

    // POI proximity triggers (stage-center).
    for (const poi of state.map.data.pois) {
      if (!poi.triggerEventName) continue;
      const d = Math.hypot(state.player.x - poi.x, state.player.y - poi.y);
      if (d < (poi.triggerRadius || 1)) {
        if (!state._firedPois) state._firedPois = new Set();
        if (!state._firedPois.has(poi.id)) {
          state._firedPois.add(poi.id);
          EventBus.emit('poiEntered', { poiId: poi.id });
          EventBus.emit(poi.triggerEventName, { poiId: poi.id });
        }
      }
    }
  }

  function draw() {
    Renderer.clear();
    Renderer.drawMap(state.map);
    Renderer.drawBuildings(state.buildings);
    Renderer.drawEntities(state.entities, state);
    Renderer.drawPlayer(state.player, state);
    Renderer.drawHud(state.hud, state);
    RhythmPanel.draw(Renderer.ctx, state.hud);
    // Top-right challenge counter.
    const cur = state.challengeCounters['riff-raisers:challenge-cure-100-zombies'] || 0;
    if (cur > 0) {
      Renderer.ctx.fillStyle = '#FFC847';
      Renderer.ctx.font = '12px system-ui';
      Renderer.ctx.textAlign = 'right'; Renderer.ctx.textBaseline = 'top';
      Renderer.ctx.fillText(`Challenge: ${cur} / 100 cured`, Renderer.canvas.width - 20, Renderer.canvas.height - 24);
    }
  }

  function nearestNPC(state, radius) {
    let best = null, bestD = radius;
    for (const e of state.entities) {
      if (!e.alive) continue;
      const def = Registry.get(e.defId);
      if (!def || def.data.faction !== 'friendly') continue;
      const d = Math.hypot(state.player.x - e.x, state.player.y - e.y);
      if (d < bestD) { best = e; bestD = d; }
    }
    return best;
  }

  function clamp(v, lo, hi) { return Math.max(lo, Math.min(hi, v)); }

  return { init };
})();

window.addEventListener('DOMContentLoaded', () => Bootstrap.init());

/* ============================================================================
 * WHAT'S MISSING vs. the design doc
 * ----------------------------------------------------------------------------
 *  • Co-op stubbed entirely (no WebSocket, no party sync).
 *  • Leaderboards POST + Elo: not wired.
 *  • ScalingRubric: declared & loaded into the Registry but applied as a
 *    flat 1.0 multiplier (single-chapter demo doesn't need it yet).
 *  • LevelCurve: loaded but XP→level isn't computed (player stays at L1).
 *  • DescriptionTemplate: loaded but not used (zombies use their static
 *    EntityDefinition.displayName).
 *  • PointOfInterest envelope (standalone "fast travel"): loaded into the
 *    Registry but not surfaced as a UI option in this build.
 *  • Building interactables: building is rendered, but the
 *    `ampPoweredOn` trigger is not bound to any action.
 *  • Item.useEffect: inventory accumulates but consumables aren't usable
 *    from the HUD (no inventory panel implemented).
 *  • All damage uses the single sonic DamageType — no element mismatch
 *    visualization yet (e.g. "wrong track" damage penalty); the matrix is
 *    consulted but only zombies + their infected-flesh armor exist.
 *  • Audio is synthesized beeps — no music tracks, ambient layer, or
 *    pattern-per-track tonality.
 * ==========================================================================*/
