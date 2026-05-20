/**
 * Mirror of contracts/kinds/EntityDefinition.schema.json.
 *
 * Most fields are nullable — an entity might be a Stat-Block-only enemy, a
 * Class-driven NPC, or a pure Dialogue tree. The shape captures all of
 * those without forcing slots that don't apply.
 */

import type { KindName } from '@arcade/types/api';

export type Faction = 'friendly' | 'neutral' | 'hostile' | 'special';

export type ModelKind = 'fbx' | 'assetBundle' | 'prefab';

export interface ModelRef {
  path?: string;
  kind?: ModelKind;
}

export interface EntityDefinitionData {
  displayName: string;
  faction: Faction;
  modelRef?: ModelRef;
  /** Logical envelopeId of a StatDefinition. */
  statBlockId?: string | null;
  /** Logical envelopeId of a ClassDefinition. */
  classId?: string | null;
  /** Ordered list of behavior keys. Concrete keys + "custom:<x>" for custom hooks. */
  behaviorTree?: string[];
  /**
   * Free-form per-behavior config. Schema marks this `additionalProperties: true`
   * so we can't enforce a shape — the editor exposes it as a JSON sub-form
   * via the GenericEditor for power users; structural editing isn't possible
   * without per-behavior schemas the framework doesn't yet have.
   */
  behaviorConfig?: Record<string, unknown>;
  /** Logical envelopeId of a LootTable. */
  lootTableId?: string | null;
  /** Logical envelopeId of a DialogueTree. */
  dialogueTreeId?: string | null;
  tags?: string[];
}

/**
 * Concrete behavior keys recognized by the framework's behavior runner.
 * "custom:<key>" is also valid (free-form) but not surfaced as a built-in.
 */
export const BUILTIN_BEHAVIORS: ReadonlyArray<{ key: string; description: string }> = [
  { key: 'Patrol', description: 'Walks a patrol path defined in behaviorConfig.Patrol.waypoints.' },
  { key: 'Aggressive', description: 'Acquires hostile targets within aggro radius and attacks.' },
  { key: 'Follow', description: 'Follows a designated player or entity at a configured distance.' },
  { key: 'Dialogue', description: 'Becomes interactable; opens dialogueTreeId on engage.' },
];

export const FACTIONS: ReadonlyArray<{ key: Faction; label: string; help: string }> = [
  { key: 'friendly', label: 'Friendly', help: 'Allied to the player. Will not attack.' },
  { key: 'neutral', label: 'Neutral', help: 'Indifferent. Reacts only when provoked.' },
  { key: 'hostile', label: 'Hostile', help: 'Attacks the player on sight.' },
  { key: 'special', label: 'Special', help: 'Bosses, story NPCs, scripted entities.' },
];

export const MODEL_KINDS: ReadonlyArray<{ key: ModelKind; label: string }> = [
  { key: 'fbx', label: 'FBX (RuntimeFbxLoader)' },
  { key: 'assetBundle', label: 'AssetBundle' },
  { key: 'prefab', label: 'Prefab' },
];

/**
 * Maps each ID-ref slot on EntityDefinition to the kind it points at.
 * Used by the ref-picker UI to filter the candidate list.
 */
export interface RefSlot {
  field: 'statBlockId' | 'classId' | 'lootTableId' | 'dialogueTreeId';
  label: string;
  kind: KindName;
  /** Help text shown beneath the picker. */
  help: string;
}

export const REF_SLOTS: ReadonlyArray<RefSlot> = [
  {
    field: 'statBlockId',
    label: 'Stat block',
    kind: 'StatDefinition',
    help: 'Base attributes — HP, damage, defenses. Scaled at runtime by ScalingRubric.',
  },
  {
    field: 'classId',
    label: 'Class',
    kind: 'ClassDefinition',
    help: 'Class-driven stat baselines and skill tree. Optional — purely stat-block enemies leave this empty.',
  },
  {
    field: 'lootTableId',
    label: 'Loot table',
    kind: 'LootTable',
    help: 'Drops on death. Empty for entities that never drop loot (story NPCs, allies).',
  },
  {
    field: 'dialogueTreeId',
    label: 'Dialogue tree',
    kind: 'DialogueTree',
    help: 'Conversation entry point. Required if behaviorTree contains "Dialogue".',
  },
];

export function defaultEntityData(): EntityDefinitionData {
  return {
    displayName: '',
    faction: 'hostile',
    modelRef: { kind: 'fbx' },
    behaviorTree: [],
    behaviorConfig: {},
    tags: [],
    statBlockId: null,
    classId: null,
    lootTableId: null,
    dialogueTreeId: null,
  };
}
