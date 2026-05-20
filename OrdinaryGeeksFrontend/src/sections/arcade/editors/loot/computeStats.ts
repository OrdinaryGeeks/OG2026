import type { LootEntry, EntryStats } from './types';

/**
 * Computes per-entry stats for the drop-rate readout.
 *
 * Probability is computed against the sum of weights of CURRENTLY-ELIGIBLE
 * entries (entries with weight > 0). Conditions are NOT considered here —
 * the editor doesn't know your game's predicate vocabulary, so we show the
 * "no conditions firing" baseline. Designers can mentally adjust.
 *
 * Expected quantity per pick is (minQty + maxQty) / 2 (uniform integer
 * range; the rounded average for an integer range is also (lo+hi)/2 since
 * we round in roll, but the editor displays the float).
 *
 * Expected drops per single roll = probability * expectedQty.
 */
export function computeStats(entries: LootEntry[]): EntryStats[] {
  const totalWeight = entries.reduce((sum, e) => sum + Math.max(0, e?.weight ?? 0), 0);
  return entries.map((e) => {
    const w = Math.max(0, e?.weight ?? 0);
    const probability = totalWeight > 0 ? w / totalWeight : 0;
    const minQ = Math.max(0, e?.minQty ?? 1);
    const maxQ = Math.max(minQ, e?.maxQty ?? 1);
    const expectedQty = (minQ + maxQ) / 2;
    return {
      probability,
      expectedQty,
      expectedPerRoll: probability * expectedQty,
    };
  });
}
