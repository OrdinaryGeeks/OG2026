import type { DialogueData, DialogueLayout, DialogueNode } from './types';

/**
 * Deterministic, dependency-free auto-layout.
 *
 * Algorithm:
 *  - BFS from rootNodeId.
 *  - Assign each node a depth (column) and an in-column index (row).
 *  - Disconnected nodes go in a final column.
 *
 * Pixel coordinates use generous spacing so edges don't overlap labels.
 */
const COL_WIDTH = 320;
const ROW_HEIGHT = 180;

export function autoLayout(data: DialogueData): DialogueLayout {
  const layout: DialogueLayout = {};
  if (data.nodes.length === 0) return layout;

  const byId = new Map(data.nodes.map((n) => [n.id, n] as const));

  // BFS depths.
  const depths = new Map<string, number>();
  const queue: string[] = [];
  if (byId.has(data.rootNodeId)) {
    queue.push(data.rootNodeId);
    depths.set(data.rootNodeId, 0);
  }
  while (queue.length > 0) {
    const id = queue.shift()!;
    const node = byId.get(id);
    if (!node) continue;
    const next = childrenOf(node).filter(Boolean) as string[];
    for (const c of next) {
      if (!depths.has(c) && byId.has(c)) {
        depths.set(c, (depths.get(id) ?? 0) + 1);
        queue.push(c);
      }
    }
  }

  // Disconnected nodes — put them in their own trailing column.
  const maxDepth = depths.size === 0 ? -1 : Math.max(...depths.values());
  for (const n of data.nodes) {
    if (!depths.has(n.id)) depths.set(n.id, maxDepth + 1);
  }

  // Group by depth, then assign rows.
  const byDepth = new Map<number, string[]>();
  for (const [id, d] of depths.entries()) {
    if (!byDepth.has(d)) byDepth.set(d, []);
    byDepth.get(d)!.push(id);
  }
  // Sort each column by node id for stability.
  for (const [, ids] of byDepth) ids.sort();

  for (const [d, ids] of byDepth.entries()) {
    ids.forEach((id, i) => {
      layout[id] = { x: d * COL_WIDTH, y: i * ROW_HEIGHT };
    });
  }
  return layout;
}

function childrenOf(node: DialogueNode): Array<string | undefined | null> {
  const out: Array<string | undefined | null> = [];
  if (node.choices) for (const c of node.choices) out.push(c.nextNodeId);
  if (node.autoAdvanceToNodeId) out.push(node.autoAdvanceToNodeId);
  return out;
}
