/**
 * Mirror of contracts/kinds/SkillDefinition.schema.json.
 *
 * The schema has two optional discriminated sub-objects: `damage` (with
 * `shape`-driven `shapeParams`) and `shielding` (with `shape`-driven
 * `radius`/`absorbAmount`/`duration`). Skills can be utility-only (no
 * damage, no shielding), pure damage, pure shielding, or both.
 */

export type CostShape = { statId: string; amount: number };

export type DamageShape = 'single' | 'linear' | 'area' | 'splash';
export type FalloffCurve = 'none' | 'linear' | 'quadratic';

export interface DamageShapeParams {
  /** area, splash. */
  radius?: number;
  /** linear. */
  length?: number;
  /** linear. */
  width?: number;
  /** splash only. */
  falloffCurve?: FalloffCurve;
}

export interface DamageSpec {
  amount: number;
  damageTypeId: string;
  shape: DamageShape;
  shapeParams?: DamageShapeParams;
}

export type ShieldingShape = 'single' | 'area';

export interface ShieldingSpec {
  shape: ShieldingShape;
  /** area only. */
  radius?: number;
  absorbAmount: number;
  duration?: number;
}

/**
 * Optional buff/debuff multipliers that apply while the skill's effect is
 * active. Lets a skill author express "reduce incoming damage by 80%" or
 * "triple outgoing damage for 8 seconds" — effects that don't fit the
 * absolute-amount shape of `damage` and `shielding`.
 *
 * This is the framework's clean answer to a problem both Tinker's Hollow
 * and Holy Mountain hit (the latter via `xExtensions` as a workaround).
 * Runtimes that consume SkillDefinition apply these factors in their
 * combat system.
 */
export interface PercentModifiersSpec {
  /** Fraction (0.0..1.0) of incoming damage absorbed. 0.8 = take 20%. */
  incomingDamageReduction?: number;
  /** Multiplier on damage the player deals. 1.0 = no change, 3.0 = triple. */
  outgoingDamageMultiplier?: number;
  /** Multiplier on healing received. 1.0 = no change. */
  incomingHealMultiplier?: number;
  /** How long the modifiers persist after cast. */
  durationSec?: number;
}

export interface SkillDefinitionData {
  displayName: string;
  description?: string;
  iconRef?: string;
  cost: CostShape;
  cooldown: number;
  range?: number;
  castTime?: number;
  animationKey?: string;
  projectileRef?: string;
  damage?: DamageSpec;
  shielding?: ShieldingSpec;
  percentModifiers?: PercentModifiersSpec;
  tags?: string[];
  /** Other SkillDefinition envelopeIds that must be unlocked first. */
  prerequisites?: string[];
}

export const DAMAGE_SHAPES: ReadonlyArray<{ key: DamageShape; label: string; help: string }> = [
  { key: 'single',  label: 'Single target', help: 'One target at the cursor.' },
  { key: 'linear',  label: 'Linear',        help: 'Rectangle along a forward axis. Uses length × width.' },
  { key: 'area',    label: 'Area',          help: 'Circle around the impact point. Uses radius.' },
  { key: 'splash',  label: 'Splash',        help: 'Circle with falloff from the impact point. Uses radius and falloffCurve.' },
];

export const SHIELDING_SHAPES: ReadonlyArray<{ key: ShieldingShape; label: string; help: string }> = [
  { key: 'single', label: 'Single', help: 'Self / single target.' },
  { key: 'area',   label: 'Area',   help: 'Circle around the caster. Uses radius.' },
];

export const FALLOFF_CURVES: ReadonlyArray<{ key: FalloffCurve; label: string }> = [
  { key: 'none',      label: 'None (uniform)' },
  { key: 'linear',    label: 'Linear (1.0 → 0.0)' },
  { key: 'quadratic', label: 'Quadratic (steep falloff)' },
];

/**
 * Which DamageShapeParams fields are relevant for each shape. The editor
 * uses this to hide irrelevant inputs and to clear stale fields when the
 * shape changes.
 */
export const DAMAGE_SHAPE_FIELDS: Record<DamageShape, ReadonlyArray<keyof DamageShapeParams>> = {
  single: [],
  linear: ['length', 'width'],
  area:   ['radius'],
  splash: ['radius', 'falloffCurve'],
};

export function defaultSkillData(): SkillDefinitionData {
  return {
    displayName: '',
    cost: { statId: '', amount: 0 },
    cooldown: 0,
    range: 0,
    castTime: 0,
    tags: [],
  };
}

/** Sensible defaults used when the author flips on `damage` for the first time. */
export function defaultDamageSpec(): DamageSpec {
  return {
    amount: 10,
    damageTypeId: '',
    shape: 'single',
    shapeParams: {},
  };
}

export function defaultShieldingSpec(): ShieldingSpec {
  return {
    shape: 'single',
    absorbAmount: 50,
    duration: 5,
  };
}

/**
 * Sensible defaults used when the author flips on `percentModifiers` for
 * the first time. We deliberately include all four fields with
 * identity-ish values so the editor has somewhere to render — the author
 * can adjust any of them or clear unwanted ones via the input's clear UX.
 */
export function defaultPercentModifiersSpec(): PercentModifiersSpec {
  return {
    incomingDamageReduction: 0,
    outgoingDamageMultiplier: 1,
    incomingHealMultiplier: 1,
    durationSec: 5,
  };
}
