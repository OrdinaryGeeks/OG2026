import type { LootTableData, LootEntry } from './types';

export interface Drop {
  itemRef: string;
  quantity: number;
}

/**
 * Simple deterministic-ish PRNG. Mulberry32. We expose a seed so the editor
 * can re-run a simulation reproducibly for debugging.
 *
 * Math.random() is fine for "give me a histogram" but reproducibility is
 * useful when a designer says "I keep getting 0 epics, is the table broken?"
 * — pinning the seed lets you compare runs.
 */
export type Rng = () => number;

export function mulberry32(seed: number): Rng {
  let t = seed >>> 0;
  return () => {
    t = (t + 0x6d2b79f5) >>> 0;
    let r = t;
    r = Math.imul(r ^ (r >>> 15), r | 1);
    r ^= r + Math.imul(r ^ (r >>> 7), r | 61);
    return ((r ^ (r >>> 14)) >>> 0) / 4294967296;
  };
}

/**
 * Resolves a tableRef to its data. Returns null if the table isn't loaded
 * or if a cycle is detected.
 */
export type TableResolver = (id: string) => LootTableData | null;

/**
 * Optional predicate for evaluating an entry's `conditions` strings.
 * Returns false to exclude the entry from the weighted pick. If null, all
 * entries are eligible regardless of conditions (matches the SDK default).
 */
export type ConditionPredicate = (condition: string) => boolean;

interface RollContext {
  rng: Rng;
  resolveTable: TableResolver | null;
  conditionPredicate: ConditionPredicate | null;
  /** ids on the call stack — populated automatically; consumers don't pass this. */
  callStack: Set<string>;
}

/**
 * Roll a single loot drop event against a table.
 *
 * Algorithm (matches the C# SDK):
 *   - Pick a roll count uniformly in [rolls.min, rolls.max].
 *   - For each roll:
 *       - Sum weights of eligible entries (positive weight, condition-passes).
 *       - If total <= 0, no drop.
 *       - Otherwise pick weighted-randomly, then either:
 *           * itemRef: emit { itemRef, quantity in [minQty, maxQty] }
 *           * tableRef: recurse with cycle detection.
 *
 * Cycle detection uses the table's own data identity tracked through the call
 * stack. The editor doesn't have stable ids for unsaved tables, so we track
 * by tableRef string. If the same id appears twice in the stack, we skip
 * (returning no drops for that branch) and emit a warning.
 */
export function roll(table: LootTableData, rng: Rng, opts?: {
  resolveTable?: TableResolver;
  conditionPredicate?: ConditionPredicate;
}): Drop[] {
  const ctx: RollContext = {
    rng,
    resolveTable: opts?.resolveTable ?? null,
    conditionPredicate: opts?.conditionPredicate ?? null,
    callStack: new Set(),
  };
  return rollInternal(table, ctx, /*tableId*/ null);
}

function rollInternal(table: LootTableData, ctx: RollContext, tableId: string | null): Drop[] {
  const drops: Drop[] = [];
  if (!table || !Array.isArray(table.entries) || table.entries.length === 0) return drops;

  // Cycle guard.
  if (tableId && ctx.callStack.has(tableId)) return drops;
  if (tableId) ctx.callStack.add(tableId);

  try {
    const min = Math.max(0, Math.floor(table.rolls?.min ?? 1));
    const max = Math.max(min, Math.floor(table.rolls?.max ?? 1));
    const rollCount = nextRange(ctx.rng, min, max);

    for (let r = 0; r < rollCount; r++) {
      const entry = pickEntry(table.entries, ctx);
      if (!entry) continue;

      if (entry.tableRef) {
        if (!ctx.resolveTable) continue;
        const child = ctx.resolveTable(entry.tableRef);
        if (!child) continue;
        const childDrops = rollInternal(child, ctx, entry.tableRef);
        for (const d of childDrops) drops.push(d);
      } else if (entry.itemRef) {
        const minQ = Math.max(0, Math.floor(entry.minQty ?? 1));
        const maxQ = Math.max(minQ, Math.floor(entry.maxQty ?? 1));
        const qty = nextRange(ctx.rng, minQ, maxQ);
        if (qty > 0) drops.push({ itemRef: entry.itemRef, quantity: qty });
      }
    }
  } finally {
    if (tableId) ctx.callStack.delete(tableId);
  }
  return drops;
}

function pickEntry(entries: LootEntry[], ctx: RollContext): LootEntry | null {
  let total = 0;
  for (const e of entries) {
    if (!e || (e.weight ?? 0) <= 0) continue;
    if (!isEligible(e, ctx.conditionPredicate)) continue;
    total += e.weight;
  }
  if (total <= 0) return null;

  const pick = ctx.rng() * total;
  let cum = 0;
  for (const e of entries) {
    if (!e || (e.weight ?? 0) <= 0) continue;
    if (!isEligible(e, ctx.conditionPredicate)) continue;
    cum += e.weight;
    if (pick <= cum) return e;
  }
  // Floating-point fallthrough — return the last eligible entry.
  for (let i = entries.length - 1; i >= 0; i--) {
    const e = entries[i];
    if (e && (e.weight ?? 0) > 0 && isEligible(e, ctx.conditionPredicate)) return e;
  }
  return null;
}

function isEligible(e: LootEntry, predicate: ConditionPredicate | null): boolean {
  if (!e.conditions || e.conditions.length === 0 || !predicate) return true;
  for (const c of e.conditions) if (!predicate(c)) return false;
  return true;
}

function nextRange(rng: Rng, lo: number, hi: number): number {
  if (hi < lo) [lo, hi] = [hi, lo];
  return lo + Math.floor(rng() * (hi - lo + 1));
}
