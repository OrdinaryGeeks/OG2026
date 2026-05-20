/**
 * Mirror of contracts/kinds/BonusDefinition.schema.json.
 *
 * Reward bonus referenced from Challenge / Quest / Loot rewards. Effects are
 * applied/removed by BonusController. The `kind` of each effect discriminates
 * which fields are meaningful — same pattern as ItemDefinition.useEffect.
 */

export type BonusEffectKind =
  | 'statBonus' | 'speedBonus'
  | 'unlockSkill' | 'grantSkill'
  | 'custom';

export interface BonusEffect {
  kind: BonusEffectKind;
  /** statBonus: which stat to modify. */
  statId?: string;
  /** statBonus / speedBonus: amount. */
  amount?: number;
  /** statBonus / speedBonus: interpret amount as a percent rather than flat. */
  isPercent?: boolean;
  /** unlockSkill / grantSkill: target skill. */
  skillId?: string;
  /** custom: per-game free-form. */
  config?: Record<string, unknown>;
}

export type StackingMode = 'replace' | 'stack' | 'ignore';

export interface BonusDefinitionData {
  displayName: string;
  description?: string;
  iconRef?: string;
  /** Seconds. 0 or negative = permanent. */
  duration?: number;
  stacking?: StackingMode;
  effects: BonusEffect[];
}

export const EFFECT_KINDS: ReadonlyArray<{ key: BonusEffectKind; label: string; help: string }> = [
  { key: 'statBonus',   label: 'Stat bonus',   help: 'Add (flat or %) to a stat. Uses statId, amount, isPercent.' },
  { key: 'speedBonus',  label: 'Speed bonus',  help: 'Move-speed modifier. Uses amount and isPercent.' },
  { key: 'unlockSkill', label: 'Unlock skill', help: 'Reveals a skill in the skill tree. Uses skillId.' },
  { key: 'grantSkill',  label: 'Grant skill',  help: 'Adds the skill directly to the player. Uses skillId.' },
  { key: 'custom',      label: 'Custom',       help: 'Free-form per-game effect. Uses config (JSON).' },
];

export const STACKING_MODES: ReadonlyArray<{ key: StackingMode; label: string; help: string }> = [
  { key: 'replace', label: 'Replace', help: 'New instance overwrites the active one (timer resets).' },
  { key: 'stack',   label: 'Stack',   help: 'Stack — both instances apply. Use carefully.' },
  { key: 'ignore',  label: 'Ignore',  help: 'New instance is dropped if one is already active.' },
];

/** Which fields are meaningful per effect kind. Drives reveal/clear logic. */
export const EFFECT_FIELDS: Record<BonusEffectKind, ReadonlyArray<keyof BonusEffect>> = {
  statBonus:   ['statId', 'amount', 'isPercent'],
  speedBonus:  ['amount', 'isPercent'],
  unlockSkill: ['skillId'],
  grantSkill:  ['skillId'],
  custom:      ['config'],
};

export function defaultBonusData(): BonusDefinitionData {
  return {
    displayName: '',
    duration: 0,
    stacking: 'replace',
    effects: [],
  };
}

export function defaultEffect(): BonusEffect {
  return { kind: 'statBonus', statId: '', amount: 1, isPercent: false };
}
