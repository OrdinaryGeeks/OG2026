import type { LootTableData } from './types';

/**
 * Static cycle detection across a LootTable graph.
 *
 * A cycle is a path in the tableRef graph that eventually returns to a table
 * already on the path. The simulator handles this safely at runtime (it stops
 * recursing), but cycles are almost always *bugs*: an author typed the wrong
 * id, or accidentally pointed a table at itself, or built a cycle that drops
 * fewer items than they planned.
 *
 * Surface them as warnings so the author sees the issue at edit time rather
 * than as quiet missing drops at simulator time.
 *
 * Inputs:
 *   - currentId: the id of the table being edited. Self-references are the
 *     most common cycle and we want to call them out specifically.
 *   - currentTable: the in-memory data for the current table (which may
 *     differ from the saved version if there are unsaved edits).
 *   - resolve: function that returns sibling tables by id (or null when
 *     unknown).
 *
 * Output: array of human-readable warnings. Empty array means no cycles.
 *
 * The graph traversal is BFS-ish (we use a stack as a path) but the answer
 * we want is "the first cycle found, by path." We report up to a few cycles
 * but stop after a reasonable cap so an extremely tangled set of tables
 * doesn't produce a wall of warnings.
 */
export function detectCycles(
  currentId: string | null,
  currentTable: LootTableData,
  resolve: (id: string) => LootTableData | null,
): string[] {
  const warnings: string[] = [];
  const MAX_WARNINGS = 5;

  // Self-reference is a one-line cycle. Call it out separately because it's
  // the most common authoring mistake.
  if (currentId) {
    for (const e of currentTable.entries ?? []) {
      if (e?.tableRef === currentId) {
        warnings.push(`Self-reference: this table has an entry pointing back to itself ("${currentId}").`);
        break;     // one self-ref warning is enough; the inline marker shows the row
      }
    }
  }

  // DFS from the current table. The path tracks nodes we've entered but
  // haven't exited yet; a back-edge into the path is a cycle.
  const path: string[] = currentId ? [currentId] : [];
  const onPath = new Set<string>(currentId ? [currentId] : []);

  // Visited-but-not-on-path nodes — DFS optimization so we don't re-explore
  // sub-graphs we've already fully cleared.
  const settled = new Set<string>();

  function visit(table: LootTableData, idForReports: string | null): void {
    if (warnings.length >= MAX_WARNINGS) return;
    for (const e of table.entries ?? []) {
      if (!e?.tableRef) continue;
      const target = e.tableRef;
      // Skip self-ref — already handled above.
      if (target === currentId && idForReports === currentId) continue;
      if (onPath.has(target)) {
        // Cycle. Report the path that returns to it.
        const cycleStart = path.indexOf(target);
        const cyclePath = [...path.slice(cycleStart), target];
        warnings.push(`Cycle: ${cyclePath.map((id) => `"${id}"`).join(' → ')}.`);
        if (warnings.length >= MAX_WARNINGS) return;
        continue;
      }
      if (settled.has(target)) continue;
      const child = resolve(target);
      if (!child) continue;     // unresolvable refs are reported elsewhere

      path.push(target);
      onPath.add(target);
      visit(child, target);
      onPath.delete(target);
      path.pop();
      settled.add(target);
    }
  }

  visit(currentTable, currentId);
  return warnings;
}

/**
 * Returns the set of entry indices in `table.entries` whose `tableRef`
 * directly contributes to a cycle starting at `currentId`. Used for inline
 * row-level markers in the editor.
 *
 * "Directly contributes" here means: the immediate child is either the
 * current table itself, or a table that transitively reaches the current
 * table. We don't dig into longer cycles between siblings, because the
 * inline marker is meant to flag THIS table's contribution.
 */
export function cyclicEntryIndices(
  currentId: string | null,
  currentTable: LootTableData,
  resolve: (id: string) => LootTableData | null,
): Set<number> {
  const flagged = new Set<number>();
  if (!currentId) return flagged;
  const entries = currentTable.entries ?? [];
  for (let i = 0; i < entries.length; i++) {
    const e = entries[i];
    if (!e?.tableRef) continue;
    if (e.tableRef === currentId) { flagged.add(i); continue; }
    if (canReach(e.tableRef, currentId, resolve)) flagged.add(i);
  }
  return flagged;
}

/**
 * True if there's a tableRef path from `fromId` back to `targetId`.
 * BFS so the caller doesn't blow the stack on long chains.
 */
function canReach(
  fromId: string,
  targetId: string,
  resolve: (id: string) => LootTableData | null,
): boolean {
  const seen = new Set<string>([fromId]);
  const queue: string[] = [fromId];
  while (queue.length > 0) {
    const id = queue.shift()!;
    const t = resolve(id);
    if (!t) continue;
    for (const e of t.entries ?? []) {
      if (!e?.tableRef) continue;
      if (e.tableRef === targetId) return true;
      if (!seen.has(e.tableRef)) {
        seen.add(e.tableRef);
        queue.push(e.tableRef);
      }
    }
  }
  return false;
}
