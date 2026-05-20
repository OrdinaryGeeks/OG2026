import { useMemo } from 'react';
import {
  ReactFlow,
  Background,
  Controls,
  type Edge,
  type Node,
  Handle,
  Position,
} from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import type { GrantedSkill } from './types';
import type { SkillSummary } from './useSkillSummaries';

/**
 * Read-only graph visualization of a class's skill tree.
 *
 * <p>Inputs:</p>
 * <ul>
 *   <li><code>grantedSkills</code> — list of <code>{skillId, atLevel}</code>
 *       from ClassDefinition.</li>
 *   <li><code>summariesById</code> — fetched display name + prerequisites
 *       for each skill envelope, from <code>useSkillSummaries</code>.</li>
 * </ul>
 *
 * <p>Layout: rows by <code>atLevel</code> (low at top, high at bottom — so
 * the tree reads top-down from "starting skills" to "endgame skills").
 * Within each row, skills are spaced horizontally by index.</p>
 *
 * <p>Edges: from each prerequisite → this skill. If a prerequisite is a
 * skill in the granted list, the edge connects two nodes. If it isn't
 * (the prerequisite exists in some SkillDefinition but the class doesn't
 * grant it), the edge dangles into a "missing" placeholder node drawn in
 * warning color — surfacing a likely authoring oversight.</p>
 *
 * <p>Read-only by design. Editing happens through the granted-skills list
 * and (for prerequisite changes) the SkillDefinition editor.</p>
 */
export interface SkillTreeViewProps {
  grantedSkills: GrantedSkill[];
  summariesById: Record<string, SkillSummary>;
  /** True while at least one summary is loading. */
  loading?: boolean;
  /** True if any summary failed. */
  hasError?: boolean;
}

const NODE_WIDTH = 160;
const NODE_HEIGHT = 56;
const COL_GAP = 30;
const ROW_GAP = 90;

interface SkillNodeData extends Record<string, unknown> {
  label: string;
  envelopeId: string;
  atLevel: number;
  variant: 'granted' | 'missing';
}

const nodeTypes = {
  skill: SkillNode,
};

export function SkillTreeView({
  grantedSkills, summariesById, loading, hasError,
}: SkillTreeViewProps) {
  const { nodes, edges } = useMemo(() => {
    return buildGraph(grantedSkills, summariesById);
  }, [grantedSkills, summariesById]);

  if (grantedSkills.length === 0) {
    return (
      <div className="card">
        <span className="muted">
          No granted skills yet. Add skills in the section above to see them
          appear here.
        </span>
      </div>
    );
  }

  return (
    <div
      className="col"
      style={{
        gap: 6,
        // ReactFlow needs an explicit height; the nodes-container takes the
        // remainder. 480px is comfortable for trees up to ~5 levels deep;
        // pan/zoom handles overflow.
        height: 480,
        border: '1px solid var(--color-border)',
        borderRadius: 'var(--radius)',
        overflow: 'hidden',
      }}
    >
      <ReactFlow
        nodes={nodes}
        edges={edges}
        nodeTypes={nodeTypes}
        fitView
        fitViewOptions={{ padding: 0.2 }}
        nodesDraggable={false}
        nodesConnectable={false}
        edgesFocusable={false}
        elementsSelectable
        proOptions={{ hideAttribution: true }}
      >
        <Background gap={16} />
        <Controls showInteractive={false} />
      </ReactFlow>
      {loading && (
        <span className="muted" style={{ fontSize: 11, padding: 4 }}>
          Loading skill summaries…
        </span>
      )}
      {hasError && (
        <span style={{ color: 'var(--color-warning)', fontSize: 11, padding: 4 }}>
          Some skill summaries failed to load. The tree may be incomplete.
        </span>
      )}
    </div>
  );
}

// ---- node component ------------------------------------------------------

function SkillNode({ data }: { data: SkillNodeData }) {
  const isMissing = data.variant === 'missing';
  return (
    <div
      style={{
        width: NODE_WIDTH,
        minHeight: NODE_HEIGHT,
        padding: '8px 10px',
        background: isMissing ? 'var(--color-bg-elev-1)' : 'var(--color-bg-elev-2)',
        border: '1px solid',
        borderColor: isMissing ? 'var(--color-warning)' : 'var(--color-accent)',
        borderStyle: isMissing ? 'dashed' : 'solid',
        borderRadius: 'var(--radius)',
        fontSize: 12,
      }}
    >
      <Handle type="target" position={Position.Top} style={{ background: 'var(--color-text-muted)' }} />
      <div style={{ fontWeight: 600 }}>{data.label}</div>
      <div className="muted" style={{ fontSize: 10, marginTop: 2 }}>
        {isMissing
          ? 'Prerequisite — not granted by this class'
          : `Level ${data.atLevel}`}
      </div>
      <Handle type="source" position={Position.Bottom} style={{ background: 'var(--color-text-muted)' }} />
    </div>
  );
}

// ---- graph layout --------------------------------------------------------

function buildGraph(
  grantedSkills: GrantedSkill[],
  summariesById: Record<string, SkillSummary>,
): { nodes: Node<SkillNodeData>[]; edges: Edge[] } {
  // Group granted by atLevel. Sort levels ascending; within each level,
  // sort by skillId for stable ordering.
  const byLevel = new Map<number, GrantedSkill[]>();
  for (const g of grantedSkills) {
    if (!g.skillId) continue;
    const arr = byLevel.get(g.atLevel) ?? [];
    arr.push(g);
    byLevel.set(g.atLevel, arr);
  }
  const levels = Array.from(byLevel.keys()).sort((a, b) => a - b);

  const grantedSet = new Set(grantedSkills.map((g) => g.skillId).filter(Boolean));

  const nodes: Node<SkillNodeData>[] = [];
  const edges: Edge[] = [];

  // First pass: place granted nodes in level rows.
  levels.forEach((level, rowIdx) => {
    const skills = (byLevel.get(level) ?? []).slice().sort((a, b) =>
      a.skillId.localeCompare(b.skillId),
    );
    const rowWidth = skills.length * NODE_WIDTH + (skills.length - 1) * COL_GAP;
    const xStart = -rowWidth / 2;
    skills.forEach((g, colIdx) => {
      const x = xStart + colIdx * (NODE_WIDTH + COL_GAP);
      const y = rowIdx * (NODE_HEIGHT + ROW_GAP);
      const summary = summariesById[g.skillId];
      nodes.push({
        id: `granted:${g.skillId}`,
        type: 'skill',
        position: { x, y },
        data: {
          label: summary?.displayName ?? g.skillId,
          envelopeId: g.skillId,
          atLevel: g.atLevel,
          variant: 'granted',
        },
      });
    });
  });

  // Second pass: collect missing prerequisites (referenced but not granted).
  // Place them in a row above the topmost granted level.
  const missingIds = new Set<string>();
  for (const g of grantedSkills) {
    const summary = summariesById[g.skillId];
    if (!summary) continue;
    for (const prereq of summary.prerequisites) {
      if (!grantedSet.has(prereq)) missingIds.add(prereq);
    }
  }
  if (missingIds.size > 0) {
    const arr = Array.from(missingIds).sort();
    const rowWidth = arr.length * NODE_WIDTH + (arr.length - 1) * COL_GAP;
    const xStart = -rowWidth / 2;
    arr.forEach((id, colIdx) => {
      const summary = summariesById[id];
      const x = xStart + colIdx * (NODE_WIDTH + COL_GAP);
      // Place above the granted rows (negative Y).
      const y = -(NODE_HEIGHT + ROW_GAP);
      nodes.push({
        id: `missing:${id}`,
        type: 'skill',
        position: { x, y },
        data: {
          label: summary?.displayName ?? id,
          envelopeId: id,
          atLevel: 0,
          variant: 'missing',
        },
      });
    });
  }

  // Third pass: edges from prerequisites → granted skills.
  for (const g of grantedSkills) {
    const summary = summariesById[g.skillId];
    if (!summary) continue;
    for (const prereq of summary.prerequisites) {
      const sourceId = grantedSet.has(prereq)
        ? `granted:${prereq}`
        : `missing:${prereq}`;
      edges.push({
        id: `e:${prereq}->${g.skillId}`,
        source: sourceId,
        target: `granted:${g.skillId}`,
        animated: false,
        style: {
          stroke: grantedSet.has(prereq) ? 'var(--color-text-muted)' : 'var(--color-warning)',
          strokeWidth: 1.5,
          strokeDasharray: grantedSet.has(prereq) ? undefined : '4 4',
        },
      });
    }
  }

  return { nodes, edges };
}
