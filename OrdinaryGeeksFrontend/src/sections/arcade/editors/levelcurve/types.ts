/**
 * Mirror of contracts/kinds/LevelCurve.schema.json. Local copy so the editor
 * doesn't depend on a generated types file — same approach LootEditor takes.
 */

export interface Keyframe {
  /** Level number, 1..maxLevel inclusive. The schema permits non-integer time but
   *  this editor snaps to integers — XP-per-level isn't a continuous concept. */
  time: number;
  /** Cumulative XP required to reach this level. */
  value: number;
  /** Optional spline tangents — not edited here, but preserved on round-trip. */
  inTangent?: number;
  outTangent?: number;
}

export interface LevelCurveData {
  maxLevel: number;
  keyframes: Keyframe[];
}

/**
 * Shape returned to the parent. The schema requires `keyframes` length ≥ 2 and
 * `maxLevel` in [1, 999]. The editor enforces both invariants — a normalized
 * value is what gets emitted to onChange.
 */
export const KEYFRAMES_MIN = 2;
export const MAX_LEVEL_LIMIT = 999;
