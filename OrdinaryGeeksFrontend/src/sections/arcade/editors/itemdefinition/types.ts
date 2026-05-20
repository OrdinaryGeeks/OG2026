/**
 * Mirror of contracts/kinds/ItemDefinition.schema.json.
 *
 * Two discriminator-shaped fields:
 *   - `category` determines whether `armorTypeId` is required (only for armor).
 *     Schema doesn't enforce conditionality — the editor surfaces it as a
 *     hint and reveals/hides the picker.
 *   - `useEffect.kind` discriminates `useEffect.config`. Like SkillDefinition's
 *     damage shape, the editor clears stale config fields on kind change.
 */

export type ItemCategory =
  | 'weapon' | 'armor' | 'consumable'
  | 'questItem' | 'currency' | 'material' | 'misc';

export type ItemRarity =
  | 'common' | 'uncommon' | 'rare'
  | 'epic' | 'legendary' | 'unique';

export type ModelKind = 'fbx' | 'assetBundle' | 'prefab';

export interface ModelRef {
  path?: string;
  kind?: ModelKind;
}

export type UseEffectKind = 'heal' | 'buff' | 'skillCast' | 'custom';

export interface UseEffect {
  kind?: UseEffectKind;
  config?: Record<string, unknown>;
}

export interface ItemDefinitionData {
  displayName: string;
  description?: string;
  category: ItemCategory;
  iconRef?: string;
  modelRef?: ModelRef;
  stackable?: boolean;
  maxStack?: number;
  rarity?: ItemRarity;
  value?: number;
  /** statId → flat bonus. Empty/undefined = no bonuses. */
  statBonuses?: Record<string, number>;
  useEffect?: UseEffect;
  /** Required when category === 'armor'. Schema doesn't enforce; editor hints. */
  armorTypeId?: string;
  tags?: string[];
}

export const ITEM_CATEGORIES: ReadonlyArray<{ key: ItemCategory; label: string; help: string }> = [
  { key: 'weapon',     label: 'Weapon',      help: 'Attack with it. Stat bonuses apply when equipped.' },
  { key: 'armor',      label: 'Armor',       help: 'Equippable defense. Requires an armorTypeId.' },
  { key: 'consumable', label: 'Consumable',  help: 'One-shot use, typically with a useEffect. Often stackable.' },
  { key: 'questItem',  label: 'Quest item',  help: 'Story-tied. Cannot be sold or dropped, by convention.' },
  { key: 'currency',   label: 'Currency',    help: 'Stackable, sellable. Usually no statBonuses or useEffect.' },
  { key: 'material',   label: 'Material',    help: 'Crafting input. Stackable.' },
  { key: 'misc',       label: 'Misc',        help: 'Anything else.' },
];

export const ITEM_RARITIES: ReadonlyArray<{ key: ItemRarity; label: string }> = [
  { key: 'common',    label: 'Common'    },
  { key: 'uncommon',  label: 'Uncommon'  },
  { key: 'rare',      label: 'Rare'      },
  { key: 'epic',      label: 'Epic'      },
  { key: 'legendary', label: 'Legendary' },
  { key: 'unique',    label: 'Unique'    },
];

export const MODEL_KINDS: ReadonlyArray<{ key: ModelKind; label: string }> = [
  { key: 'fbx',         label: 'FBX (RuntimeFbxLoader)' },
  { key: 'assetBundle', label: 'AssetBundle' },
  { key: 'prefab',      label: 'Prefab' },
];

export const USE_EFFECT_KINDS: ReadonlyArray<{ key: UseEffectKind; label: string; help: string }> = [
  { key: 'heal',      label: 'Heal',       help: 'Restore HP. Config: { amount: number, statId?: "hp" }.' },
  { key: 'buff',      label: 'Buff',       help: 'Apply a temporary stat bonus. Config: { statId, amount, duration }.' },
  { key: 'skillCast', label: 'Skill cast', help: 'Cast a SkillDefinition by id. Config: { skillId }.' },
  { key: 'custom',    label: 'Custom',     help: 'Free-form effect dispatched to a per-game handler. Config: per-game.' },
];

export function defaultItemData(): ItemDefinitionData {
  return {
    displayName: '',
    category: 'misc',
    rarity: 'common',
    stackable: false,
    maxStack: 1,
    value: 0,
    modelRef: { kind: 'fbx' },
    statBonuses: {},
    tags: [],
  };
}

export function defaultUseEffect(): UseEffect {
  return { kind: 'heal', config: { amount: 25 } };
}
