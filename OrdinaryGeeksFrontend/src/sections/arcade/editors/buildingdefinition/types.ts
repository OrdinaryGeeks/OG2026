/**
 * Mirror of contracts/kinds/BuildingDefinition.schema.json.
 *
 * A placeable building or large prop. Key complexity is `interactables[]` —
 * local-space points the player can interact with — each with a `kind`
 * discriminator.
 */

export type ModelKind = 'fbx' | 'assetBundle' | 'prefab';

export interface ModelRef {
  path?: string;
  kind?: ModelKind;
}

export interface Footprint {
  width: number;
  depth: number;
  height?: number;
}

export type InteractableKind = 'door' | 'container' | 'npc' | 'sign' | 'trigger' | 'custom';

export interface Interactable {
  id: string;
  x: number;
  y: number;
  z: number;
  kind?: InteractableKind;
  triggerEventName?: string;
  config?: Record<string, unknown>;
}

export interface BuildingDefinitionData {
  displayName: string;
  modelRef: ModelRef;
  footprint: Footprint;
  interactables?: Interactable[];
}

export const MODEL_KINDS: ReadonlyArray<{ key: ModelKind; label: string }> = [
  { key: 'fbx',         label: 'FBX (RuntimeFbxLoader)' },
  { key: 'assetBundle', label: 'AssetBundle' },
  { key: 'prefab',      label: 'Prefab' },
];

export const INTERACTABLE_KINDS: ReadonlyArray<{ key: InteractableKind; label: string; help: string }> = [
  { key: 'door',      label: 'Door',      help: 'Opens/closes; transitions a player to another zone if configured.' },
  { key: 'container', label: 'Container', help: 'Loot or storage. Config typically holds lootTableId.' },
  { key: 'npc',       label: 'NPC',       help: 'Spawns an EntityDefinition at this point. Config: { entityId }.' },
  { key: 'sign',      label: 'Sign',      help: 'Read-only text. Config: { text }.' },
  { key: 'trigger',   label: 'Trigger',   help: 'Fires triggerEventName when entered. Stateless.' },
  { key: 'custom',    label: 'Custom',    help: 'Per-game free-form. Config is whatever your handler expects.' },
];

export function defaultBuildingData(): BuildingDefinitionData {
  return {
    displayName: '',
    modelRef: { kind: 'fbx' },
    footprint: { width: 4, depth: 4, height: 3 },
    interactables: [],
  };
}

export function defaultInteractable(index: number): Interactable {
  return { id: `i-${index + 1}`, x: 0, y: 0, z: 0, kind: 'door' };
}
