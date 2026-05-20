import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  ReactFlow,
  Background,
  Controls,
  MiniMap,
  type Edge,
  type Node,
  type NodeProps,
  type EdgeChange,
  type NodeChange,
  applyNodeChanges,
  Handle,
  Position,
  ConnectionMode,
  type Connection,
} from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import type { EditorProps } from '../registry';
import type { DialogueData, DialogueNode } from './types';
import { autoLayout } from './useGraphLayout';
import { NodeInspector } from './NodeInspector';

/**
 * Specialty editor for DialogueTree envelopes.
 *
 * Layout:
 *   Left:    graph canvas (drag nodes, drag edges between nodes).
 *   Right:   inspector for the selected node — edits text, speaker, choices, etc.
 *   Top bar: add-node button, root indicator, layout reset.
 *
 * Persistence:
 *   - The envelope's `data` field carries DialogueData (rootNodeId + nodes[]).
 *   - The schema doesn't allow extra properties, so node POSITIONS are stored
 *     in localStorage keyed by envelope id. Dropping localStorage just falls
 *     back to auto-layout — the dialogue itself is intact.
 */
export function DialogueEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  // Coerce + normalize incoming data so the editor never NPEs on a fresh envelope.
  const data: DialogueData = useMemo(() => {
    const v = (value as Partial<DialogueData> | null | undefined) ?? null;
    if (!v || !Array.isArray(v.nodes) || v.nodes.length === 0) {
      const seed: DialogueNode = { id: 'start', speakerId: 'narrator', text: 'New dialogue.' };
      return { rootNodeId: 'start', nodes: [seed] };
    }
    return {
      rootNodeId: v.rootNodeId ?? v.nodes[0]!.id,
      nodes: v.nodes as DialogueNode[],
    };
  }, [value]);

  const update = useCallback((next: DialogueData) => onChange(next as unknown), [onChange]);

  // ---------------------------------------------------------------------
  // Layout: persisted to localStorage; missing entries auto-layout.
  // We don't have the envelope id in scope — use a hash of node ids as key.
  // It's not collision-proof but it's good enough for admin convenience.
  // ---------------------------------------------------------------------
  const layoutKey = useMemo(() => {
    const ids = data.nodes.map((n) => n.id).sort().join('|');
    return `arcadeforge.admin.dialogue.layout.${hashString(ids)}`;
  }, [data.nodes]);

  const [positions, setPositions] = useState<Record<string, { x: number; y: number }>>(() => {
    try {
      const raw = localStorage.getItem(layoutKey);
      if (raw) return JSON.parse(raw) as Record<string, { x: number; y: number }>;
    } catch { /* ignore */ }
    return autoLayout(data);
  });

  // Re-seed positions for any newly-introduced nodes (without disturbing existing).
  useEffect(() => {
    setPositions((prev) => {
      const missing = data.nodes.filter((n) => !prev[n.id]);
      if (missing.length === 0) return prev;
      const auto = autoLayout(data);
      const next = { ...prev };
      for (const m of missing) next[m.id] = auto[m.id] ?? { x: 0, y: 0 };
      return next;
    });
  }, [data]);

  // Persist layout on change.
  useEffect(() => {
    try { localStorage.setItem(layoutKey, JSON.stringify(positions)); } catch { /* ignore */ }
  }, [layoutKey, positions]);

  // ---------------------------------------------------------------------
  // Graph state — derived from data + positions.
  // ---------------------------------------------------------------------
  const nodes: Node[] = useMemo(
    () => data.nodes.map((n) => ({
      id: n.id,
      position: positions[n.id] ?? { x: 0, y: 0 },
      data: { node: n, isRoot: n.id === data.rootNodeId },
      type: 'dialogueNode',
      draggable: !disabled,
    })),
    [data, positions, disabled],
  );

  const edges: Edge[] = useMemo(() => {
    const out: Edge[] = [];
    for (const n of data.nodes) {
      (n.choices ?? []).forEach((c, i) => {
        if (c.nextNodeId) {
          out.push({
            id: `${n.id}->${c.nextNodeId}#${i}`,
            source: n.id,
            target: c.nextNodeId,
            label: truncate(c.text, 32),
            labelStyle: { fontSize: 11 },
            labelBgStyle: { fill: 'rgba(20, 22, 30, 0.85)' },
            labelBgPadding: [4, 2],
            labelBgBorderRadius: 4,
          });
        }
      });
      if (n.autoAdvanceToNodeId) {
        out.push({
          id: `${n.id}->${n.autoAdvanceToNodeId}#auto`,
          source: n.id,
          target: n.autoAdvanceToNodeId,
          label: '↪ auto',
          animated: true,
          labelStyle: { fontSize: 11, fontStyle: 'italic' },
          style: { strokeDasharray: '4 4' },
        });
      }
    }
    return out;
  }, [data]);

  // ---------------------------------------------------------------------
  // Selection + inspector
  // ---------------------------------------------------------------------
  const [selectedId, setSelectedId] = useState<string>(data.rootNodeId);
  const selectedNode = data.nodes.find((n) => n.id === selectedId) ?? data.nodes[0]!;

  // Track id renames so selection survives.
  const replaceNode = (oldId: string, next: DialogueNode) => {
    const renamed = next.id !== oldId;
    if (renamed) {
      // Reject collision.
      if (data.nodes.some((n) => n.id === next.id)) {
        alert(`Node id "${next.id}" already exists.`);
        return;
      }
    }
    const newNodes = data.nodes.map((n) => {
      if (n.id !== oldId) {
        // Rewrite references to the renamed id from other nodes.
        if (renamed) {
          const remappedChoices = n.choices?.map((c) =>
            c.nextNodeId === oldId ? { ...c, nextNodeId: next.id } : c,
          );
          const remappedAuto = n.autoAdvanceToNodeId === oldId ? next.id : n.autoAdvanceToNodeId;
          if (remappedChoices !== n.choices || remappedAuto !== n.autoAdvanceToNodeId) {
            return { ...n, choices: remappedChoices, autoAdvanceToNodeId: remappedAuto };
          }
        }
        return n;
      }
      return next;
    });
    const nextRoot = data.rootNodeId === oldId && renamed ? next.id : data.rootNodeId;
    if (renamed) {
      setPositions((p) => {
        const { [oldId]: oldPos, ...rest } = p;
        return { ...rest, [next.id]: oldPos ?? { x: 0, y: 0 } };
      });
      setSelectedId(next.id);
    }
    update({ rootNodeId: nextRoot, nodes: newNodes });
  };

  const addNode = () => {
    if (disabled) return;
    const id = uniqueId('node', new Set(data.nodes.map((n) => n.id)));
    const n: DialogueNode = { id, speakerId: 'narrator', text: 'New line.' };
    // Place near the currently selected node so it's not lost off-screen.
    const anchor = positions[selectedNode.id] ?? { x: 0, y: 0 };
    setPositions((p) => ({ ...p, [id]: { x: anchor.x + 280, y: anchor.y + 60 } }));
    update({ ...data, nodes: [...data.nodes, n] });
    setSelectedId(id);
  };

  const deleteSelected = () => {
    if (disabled) return;
    if (selectedNode.id === data.rootNodeId) return;
    const remaining = data.nodes.filter((n) => n.id !== selectedNode.id);
    // Strip dangling references.
    const cleaned = remaining.map((n) => ({
      ...n,
      choices: n.choices?.map((c) => (c.nextNodeId === selectedNode.id ? { ...c, nextNodeId: null } : c)),
      autoAdvanceToNodeId: n.autoAdvanceToNodeId === selectedNode.id ? null : n.autoAdvanceToNodeId,
    }));
    update({ ...data, nodes: cleaned });
    setSelectedId(data.rootNodeId);
  };

  const setRootToSelected = () => {
    if (disabled) return;
    update({ ...data, rootNodeId: selectedNode.id });
  };

  // ---------------------------------------------------------------------
  // ReactFlow event wiring
  // ---------------------------------------------------------------------
  const onNodesChange = (changes: NodeChange[]) => {
    if (disabled) return;
    // Update positions only; everything else is derived from data.
    const updated = applyNodeChanges(changes, nodes);
    setPositions((p) => {
      const next = { ...p };
      for (const u of updated) next[u.id] = u.position;
      return next;
    });
  };

  // edges are derived; change events are no-ops for now.
  const onEdgesChange = (_changes: EdgeChange[]) => { /* derived; ignore */ };

  /**
   * Connect: drag from a source node to a target. We add a new "untitled" choice
   * to the source node pointing to the target. The user can rename it in the
   * inspector. If the source already has an autoAdvance target, dragging
   * a connection clears autoAdvance and adds a choice.
   */
  const onConnect = (conn: Connection) => {
    if (disabled || !conn.source || !conn.target) return;
    const src = data.nodes.find((n) => n.id === conn.source);
    if (!src) return;
    const choices = (src.choices ?? []).slice();
    choices.push({ text: 'Continue', nextNodeId: conn.target });
    const updatedSrc: DialogueNode = { ...src, choices, autoAdvanceToNodeId: null };
    update({ ...data, nodes: data.nodes.map((n) => (n.id === src.id ? updatedSrc : n)) });
    setSelectedId(src.id);
  };

  const onResetLayout = () => {
    setPositions(autoLayout(data));
  };

  // Custom node renderer
  const nodeTypes = useMemo(() => ({ dialogueNode: DialogueNodeView }), []);

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr 360px', gap: 16, height: 640 }}>
      <div className="col" style={{ gap: 8 }}>
        <div className="row">
          <button className="primary" onClick={addNode} disabled={disabled}>+ Add node</button>
          <button onClick={onResetLayout} disabled={disabled} title="Recompute auto-layout from edges">Reset layout</button>
          <div className="spacer" />
          <span className="muted" style={{ fontSize: 12 }}>
            Root: <code>{data.rootNodeId}</code>
          </span>
        </div>
        <div
          className="card"
          style={{
            padding: 0,
            overflow: 'hidden',
            height: '100%',
            // Scope React Flow's CSS resets to its container.
            position: 'relative',
          }}
        >
          <ReactFlow
            nodes={nodes}
            edges={edges}
            onNodesChange={onNodesChange}
            onEdgesChange={onEdgesChange}
            onConnect={onConnect}
            onNodeClick={(_e, n) => setSelectedId(n.id)}
            nodeTypes={nodeTypes}
            connectionMode={ConnectionMode.Loose}
            fitView
            fitViewOptions={{ padding: 0.15 }}
            proOptions={{ hideAttribution: true }}
          >
            <Background gap={24} size={1} />
            <Controls showInteractive={false} />
            <MiniMap pannable zoomable />
          </ReactFlow>
        </div>
      </div>

      <div className="card" style={{ overflow: 'auto' }}>
        <NodeInspector
          node={selectedNode}
          data={data}
          isRoot={selectedNode.id === data.rootNodeId}
          disabled={disabled ?? false}
          onChange={(next) => replaceNode(selectedNode.id, next)}
          onDelete={deleteSelected}
          onSetRoot={setRootToSelected}
        />
      </div>
    </div>
  );
}

// -------------------------------------------------------------------------
// Custom node view
// -------------------------------------------------------------------------
interface DialogueNodeData {
  node: DialogueNode;
  isRoot: boolean;
}

function DialogueNodeView({ data, selected }: NodeProps) {
  const { node, isRoot } = data as unknown as DialogueNodeData;
  const speakerColor = speakerHue(node.speakerId);
  return (
    <div
      style={{
        background: 'var(--color-bg-elev-1, #1c1f29)',
        border: `2px solid ${selected ? 'var(--color-accent, #f5b73a)' : 'var(--color-border, #2a2e3a)'}`,
        borderRadius: 8,
        padding: 10,
        minWidth: 200,
        maxWidth: 240,
        color: 'var(--color-text, #e8e8ec)',
        boxShadow: selected ? '0 0 0 3px rgba(245, 183, 58, 0.25)' : undefined,
      }}
    >
      <Handle type="target" position={Position.Left} />
      <div style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 11 }}>
        <span
          style={{
            display: 'inline-block',
            width: 8,
            height: 8,
            borderRadius: 4,
            background: speakerColor,
          }}
        />
        <span style={{ color: 'var(--color-text-muted, #8a8e9c)', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
          {node.speakerId}
        </span>
        {isRoot && (
          <span style={{ marginLeft: 'auto', fontSize: 10, color: 'var(--color-accent, #f5b73a)', fontWeight: 600 }}>
            ROOT
          </span>
        )}
      </div>
      <div style={{ marginTop: 6, fontSize: 12, lineHeight: 1.4, maxHeight: 64, overflow: 'hidden' }}>
        {truncate(node.text, 140)}
      </div>
      <div style={{ marginTop: 6, fontSize: 10, color: 'var(--color-text-muted, #8a8e9c)' }}>
        <code>{node.id}</code>
        {node.choices && node.choices.length > 0 && (
          <span style={{ marginLeft: 8 }}>· {node.choices.length} {node.choices.length === 1 ? 'choice' : 'choices'}</span>
        )}
        {node.autoAdvanceToNodeId && <span style={{ marginLeft: 8 }}>· auto-advance</span>}
      </div>
      <Handle type="source" position={Position.Right} />
    </div>
  );
}

// -------------------------------------------------------------------------
// Helpers
// -------------------------------------------------------------------------
function truncate(s: string, max: number): string {
  return s.length > max ? s.slice(0, max - 1) + '…' : s;
}

function uniqueId(prefix: string, taken: Set<string>): string {
  for (let i = 1; i < 10000; i++) {
    const candidate = `${prefix}-${i}`;
    if (!taken.has(candidate)) return candidate;
  }
  return `${prefix}-${Date.now().toString(36)}`;
}

function hashString(s: string): string {
  // FNV-1a 32-bit. Stable, good enough for a localStorage key.
  let h = 0x811c9dc5;
  for (let i = 0; i < s.length; i++) {
    h ^= s.charCodeAt(i);
    h = (h + ((h << 1) + (h << 4) + (h << 7) + (h << 8) + (h << 24))) >>> 0;
  }
  return h.toString(16);
}

function speakerHue(speakerId: string): string {
  // Stable hue from speaker id so each speaker reads at a glance.
  if (speakerId === 'player') return '#7ed4a3';
  if (speakerId === 'narrator') return '#9aa1b6';
  let h = 0;
  for (let i = 0; i < speakerId.length; i++) h = (h * 31 + speakerId.charCodeAt(i)) >>> 0;
  return `hsl(${h % 360}, 55%, 65%)`;
}
