/**
 * Mirror of contracts/kinds/ScalingRubric.schema.json. Local copy, same
 * approach as the other editors — keeps the editor independent of any
 * generated types.
 */

export interface CurveKeyframe {
  /** Domain value: gameTime in seconds, playerLevel as int, zoneLevel as int. */
  time: number;
  /** Multiplier value at this time. 1.0 is the "no scaling" baseline. */
  value: number;
  /** Spline tangents — preserved on round-trip but not edited via the chart. */
  inTangent?: number;
  outTangent?: number;
}

export type WrapMode = 'clamp' | 'loop' | 'pingpong';

export interface ScalingCurve {
  keyframes: CurveKeyframe[];
  preWrap?: WrapMode;
  postWrap?: WrapMode;
}

export type CombineMode = 'multiply' | 'add' | 'max';

export interface AppliesTo {
  enemyHp?: boolean;
  enemyDamage?: boolean;
  lootDropRate?: boolean;
  lootTier?: boolean;
}

export interface ScalingRubricData {
  combineMode?: CombineMode;
  byGameTime: ScalingCurve;
  byPlayerLevel: ScalingCurve;
  byZoneLevel: ScalingCurve;
  appliesTo?: AppliesTo;
}

/** Which curve we're talking about — used for axis labels and time snapping. */
export type CurveAxisKey = 'byGameTime' | 'byPlayerLevel' | 'byZoneLevel';

export interface AxisMetadata {
  key: CurveAxisKey;
  /** Short label used in UI. */
  label: string;
  /** Long-form help shown beneath the curve. */
  description: string;
  /** X-axis title shown on the chart. */
  xAxisTitle: string;
  /** Domain default — the highest reasonable time value when no keyframes exist. */
  defaultMaxTime: number;
  /**
   * Whether time snaps to integers. gameTime is continuous (seconds), the
   * level axes are discrete (whole levels only).
   */
  snapTimeToInteger: boolean;
  /** Color used to render this curve in the multi-curve overlay. */
  color: string;
}

export const AXIS_METADATA: Record<CurveAxisKey, AxisMetadata> = {
  byGameTime: {
    key: 'byGameTime',
    label: 'By game time',
    description:
      'Multiplier as a function of session elapsed time. Useful for "endless" modes where world difficulty climbs over the run.',
    xAxisTitle: 'Game time (seconds)',
    defaultMaxTime: 600, // 10 min
    snapTimeToInteger: false,
    color: 'var(--color-accent)',
  },
  byPlayerLevel: {
    key: 'byPlayerLevel',
    label: 'By player level',
    description:
      "Multiplier as a function of the leading player's level. Tunes encounters to the party's power curve.",
    xAxisTitle: 'Player level',
    defaultMaxTime: 50,
    snapTimeToInteger: true,
    color: 'var(--color-warning)',
  },
  byZoneLevel: {
    key: 'byZoneLevel',
    label: 'By zone level',
    description:
      "Multiplier from the zone's authored difficulty rating. Lets a single rubric tune both starting areas and end-game.",
    xAxisTitle: 'Zone level',
    defaultMaxTime: 30,
    snapTimeToInteger: true,
    color: '#9d70ff', // purple — third color must be distinct from accent + warning
  },
};

/** Default identity curve: multiplier 1.0 across the domain. Used for new envelopes. */
export function defaultCurve(axisKey: CurveAxisKey): ScalingCurve {
  const meta = AXIS_METADATA[axisKey];
  return {
    keyframes: [
      { time: 0, value: 1.0 },
      { time: meta.defaultMaxTime, value: 1.0 },
    ],
    preWrap: 'clamp',
    postWrap: 'clamp',
  };
}

/** Schema-required fields for a brand-new envelope. */
export function defaultRubricData(): ScalingRubricData {
  return {
    combineMode: 'multiply',
    byGameTime: defaultCurve('byGameTime'),
    byPlayerLevel: defaultCurve('byPlayerLevel'),
    byZoneLevel: defaultCurve('byZoneLevel'),
    appliesTo: {
      enemyHp: true,
      enemyDamage: true,
      lootDropRate: true,
      lootTier: true,
    },
  };
}
