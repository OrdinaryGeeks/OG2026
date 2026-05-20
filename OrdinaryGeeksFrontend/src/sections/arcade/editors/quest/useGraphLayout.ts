import type { QuestData, QuestLayout, QuestStep } from './types';

/**
 * Deterministic, dependency-free auto-layout for quest steps.
 *
 * Algorithm:
 *  - Find roots: any step that no other step lists in `nextStepIds`. If
 *    nothing points at any step (or the graph is otherwise broken), fall
 *    back to "step at index 0 is the root."
 *  - BFS from roots. Multiple roots get separate columns, stacked vertically.
 *  - Disconnected steps go in a final column.
 *
 * Same shape as the dialogue editor's autoLayout — kept separate because
 * the input shape (steps array + nextStepIds) differs from dialogue (nodes
 * with choices + nextNodeId).
 */

const COL_WIDTH = 280;
const ROW_HEIGHT = 160;

export function autoLayout(data: QuestData): QuestLayout {
  const layout: QuestLayout = {};
  if (data.steps.length === 0) return layout;

  const byId = new Map(data.steps.map((s) => [s.id, s] as const));

  // Find roots (no in-edges).
  const incoming = new Set<string>();
  for (const s of data.steps) {
    for (const nx of s.nextStepIds ?? []) incoming.add(nx);
  }
  let roots = data.steps.filter((s) => !incoming.has(s.id)).map((s) => s.id);
  if (roots.length === 0 && data.steps[0]) roots = [data.steps[0].id];

  // BFS depths from each root in turn. A step reachable from multiple roots
  // gets the smallest depth.
  const depths = new Map<string, number>();
  for (const r of roots) {
    if (depths.has(r)) continue;
    depths.set(r, 0);
    const queue = [r];
    while (queue.length > 0) {
      const id = queue.shift()!;
      const node = byId.get(id);
      if (!node) continue;
      for (const c of node.nextStepIds ?? []) {
        if (!byId.has(c)) continue;
        const candidate = (depths.get(id) ?? 0) + 1;
        if (!depths.has(c) || candidate < (depths.get(c) ?? Infinity)) {
          depths.set(c, candidate);
          queue.push(c);
        }
      }
    }
  }

  // Disconnected steps go in their own trailing column.
  const maxDepth = depths.size === 0 ? -1 : Math.max(...depths.values());
  for (const s of data.steps) {
    if (!depths.has(s.id)) depths.set(s.id, maxDepth + 1);
  }

  // Group by depth, then assign rows.
  const byDepth = new Map<number, string[]>();
  for (const [id, d] of depths.entries()) {
    if (!byDepth.has(d)) byDepth.set(d, []);
    byDepth.get(d)!.push(id);
  }
  for (const [, ids] of byDepth) ids.sort();

  for (const [d, ids] of byDepth.entries()) {
    ids.forEach((id, i) => {
      layout[id] = { x: d * COL_WIDTH, y: i * ROW_HEIGHT };
    });
  }
  return layout;
}

/** Helper for the editor: which step ids appear in another step's nextStepIds? */
export function isTerminal(step: QuestStep): boolean {
  return !step.nextStepIds || step.nextStepIds.length === 0;
}
