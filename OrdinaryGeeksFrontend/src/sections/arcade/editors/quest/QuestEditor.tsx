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
import type { QuestData, QuestStep } from './types';
import { autoLayout, isTerminal } from './useGraphLayout';
import { StepInspector } from './StepInspector';

/**
 * Specialty editor for QuestDefinition envelopes.
 *
 * Layout:
 *   Top-left:    graph canvas (drag steps, drag edges between steps).
 *   Top-right:   inspector for the selected step.
 *   Bottom card: quest header (name, description, prereqs, isRepeatable) +
 *                rewards block (XP, loot table, bonus ids, unlocks).
 *
 * The graph uses xyflow (already a dependency for DialogueEditor). Quest
 * positions are persisted in localStorage keyed by a hash of the step ids
 * — same approach Dialogue takes.
 *
 * Schema considerations:
 *   - Steps require min 1; we seed a default if the envelope is empty.
 *   - "Terminal" means `nextStepIds.length === 0`; rewards fire there.
 *     Multiple terminal steps are allowed (parallel conclusions); the inspector
 *     surfaces the terminal-ness as a badge so it's not invisible.
 *   - Step ids must be unique within the quest. Renames cascade through other
 *     steps' nextStepIds.
 */
export function QuestEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  // Coerce + normalize incoming data.
  const data: QuestData = useMemo(() => {
    const v = (value as Partial<QuestData> | null | undefined) ?? null;
    if (!v || !Array.isArray(v.steps) || v.steps.length === 0) {
      const seed: QuestStep = { id: 'start', type: 'talkTo', description: 'Talk to someone.' };
      return { name: v?.name ?? 'New Quest', steps: [seed] };
    }
    return {
      name: v.name ?? 'Untitled Quest',
      description: v.description,
      prereqQuestIds: v.prereqQuestIds,
      steps: v.steps as QuestStep[],
      rewardLootTableId: v.rewardLootTableId,
      rewardXp: v.rewardXp,
      rewardBonusIds: v.rewardBonusIds,
      rewardUnlocksQuestIds: v.rewardUnlocksQuestIds,
      isRepeatable: v.isRepeatable,
      tags: v.tags,
    };
  }, [value]);

  const update = useCallback((next: QuestData) => onChange(next as unknown), [onChange]);

  // ---------------------------------------------------------------------
  // Layout: persisted to localStorage; missing entries auto-layout.
  // ---------------------------------------------------------------------
  const layoutKey = useMemo(() => {
    const ids = data.steps.map((s) => s.id).sort().join('|');
    return `arcadeforge.admin.quest.layout.${hashString(ids)}`;
  }, [data.steps]);

  const [positions, setPositions] = useState<Record<string, { x: number; y: number }>>(() => {
    try {
      const raw = localStorage.getItem(layoutKey);
      if (raw) return JSON.parse(raw) as Record<string, { x: number; y: number }>;
    } catch { /* ignore */ }
    return autoLayout(data);
  });

  // Re-seed positions for any newly-introduced steps (without disturbing existing).
  useEffect(() => {
    setPositions((prev) => {
      const missing = data.steps.filter((s) => !prev[s.id]);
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
    () => data.steps.map((s) => ({
      id: s.id,
      position: positions[s.id] ?? { x: 0, y: 0 },
      data: { step: s, terminal: isTerminal(s) },
      type: 'questStep',
      draggable: !disabled,
    })),
    [data, positions, disabled],
  );

  const edges: Edge[] = useMemo(() => {
    const out: Edge[] = [];
    for (const s of data.steps) {
      (s.nextStepIds ?? []).forEach((target, i) => {
        out.push({
          id: `${s.id}->${target}#${i}`,
          source: s.id,
          target,
          labelBgStyle: { fill: 'rgba(20, 22, 30, 0.85)' },
        });
      });
    }
    return out;
  }, [data]);

  // ---------------------------------------------------------------------
  // Selection + inspector
  // ---------------------------------------------------------------------
  const [selectedId, setSelectedId] = useState<string>(data.steps[0]!.id);
  const selectedStep = data.steps.find((s) => s.id === selectedId) ?? data.steps[0]!;

  /**
   * Replace one step in the array. Handles id renames by rewriting any
   * other step's `nextStepIds` that referenced the old id, and migrates
   * the layout entry to the new id.
   */
  const replaceStep = (oldId: string, next: QuestStep) => {
    const renamed = next.id !== oldId;
    if (renamed) {
      if (data.steps.some((s) => s.id === next.id)) {
        alert(`Step id "${next.id}" already exists.`);
        return;
      }
    }
    const newSteps = data.steps.map((s) => {
      if (s.id !== oldId) {
        // Rewrite references to the renamed id.
        if (renamed) {
          const remapped = s.nextStepIds?.map((id) => (id === oldId ? next.id : id));
          if (remapped !== s.nextStepIds) {
            return { ...s, nextStepIds: remapped };
          }
        }
        return s;
      }
      return next;
    });
    if (renamed) {
      setPositions((p) => {
        const { [oldId]: oldPos, ...rest } = p;
        return { ...rest, [next.id]: oldPos ?? { x: 0, y: 0 } };
      });
      setSelectedId(next.id);
    }
    update({ ...data, steps: newSteps });
  };

  const addStep = () => {
    if (disabled) return;
    const id = uniqueId('step', new Set(data.steps.map((s) => s.id)));
    const s: QuestStep = { id, type: 'talkTo' };
    // Place near the currently selected step so it's not lost off-screen.
    const anchor = positions[selectedStep.id] ?? { x: 0, y: 0 };
    setPositions((p) => ({ ...p, [id]: { x: anchor.x + 280, y: anchor.y + 60 } }));
    update({ ...data, steps: [...data.steps, s] });
    setSelectedId(id);
  };

  const deleteSelected = () => {
    if (disabled) return;
    if (data.steps.length <= 1) {
      alert('A quest needs at least one step.');
      return;
    }
    const remaining = data.steps.filter((s) => s.id !== selectedStep.id);
    // Strip dangling references from other steps' nextStepIds.
    const cleaned = remaining.map((s) => ({
      ...s,
      nextStepIds: s.nextStepIds?.filter((id) => id !== selectedStep.id),
    }));
    update({ ...data, steps: cleaned });
    setSelectedId(cleaned[0]!.id);
  };

  // ---------------------------------------------------------------------
  // ReactFlow event wiring
  // ---------------------------------------------------------------------
  const onNodesChange = (changes: NodeChange[]) => {
    if (disabled) return;
    const updated = applyNodeChanges(changes, nodes);
    setPositions((p) => {
      const next = { ...p };
      for (const u of updated) next[u.id] = u.position;
      return next;
    });
  };

  const onEdgesChange = (_changes: EdgeChange[]) => { /* derived; ignore */ };

  /** Drag a connection from source step to target step → adds target to source.nextStepIds. */
  const onConnect = (conn: Connection) => {
    if (disabled || !conn.source || !conn.target) return;
    if (conn.source === conn.target) return;     // self-loops aren't useful in quest graphs
    const src = data.steps.find((s) => s.id === conn.source);
    if (!src) return;
    const existing = src.nextStepIds ?? [];
    if (existing.includes(conn.target)) return;
    const updated: QuestStep = { ...src, nextStepIds: [...existing, conn.target] };
    update({ ...data, steps: data.steps.map((s) => (s.id === src.id ? updated : s)) });
    setSelectedId(src.id);
  };

  const onResetLayout = () => setPositions(autoLayout(data));

  const nodeTypes = useMemo(() => ({ questStep: QuestStepView }), []);

  // ---------------------------------------------------------------------
  // Header / rewards updates
  // ---------------------------------------------------------------------
  const setHeader = (patch: Partial<QuestData>) => update({ ...data, ...patch });

  // Helpers for the comma-separated id arrays in the header/rewards block.
  // Authors edit the strings directly; we tolerant-parse them on each keystroke.
  const idsToText = (arr: string[] | undefined) => (arr ?? []).join(', ');
  const textToIds = (s: string): string[] =>
    s.split(',').map((x) => x.trim()).filter((x) => x.length > 0);

  const terminalCount = data.steps.filter(isTerminal).length;

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ---- Graph + inspector ---- */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 360px', gap: 16, height: 560 }}>
        <div className="col" style={{ gap: 8 }}>
          <div className="row">
            <button className="primary" onClick={addStep} disabled={disabled}>+ Add step</button>
            <button onClick={onResetLayout} disabled={disabled} title="Recompute auto-layout from edges">
              Reset layout
            </button>
            <div className="spacer" />
            <span className="muted" style={{ fontSize: 12 }}>
              {data.steps.length} step{data.steps.length === 1 ? '' : 's'} · {terminalCount} terminal
            </span>
          </div>
          <div
            className="card"
            style={{ padding: 0, overflow: 'hidden', height: '100%', position: 'relative' }}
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
          <StepInspector
            step={selectedStep}
            data={data}
            disabled={disabled ?? false}
            onChange={(next) => replaceStep(selectedStep.id, next)}
            onDelete={deleteSelected}
          />
        </div>
      </div>

      {/* ---- Header ---- */}
      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <div className="col" style={{ gap: 12 }}>
          <strong style={{ fontSize: 13 }}>Quest header</strong>
          <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
            <label className="col" style={{ gap: 2, fontSize: 12, flex: 1, minWidth: 220 }}>
              <span className="muted">Name</span>
              <input
                value={data.name}
                maxLength={128}
                disabled={disabled}
                onChange={(e) => setHeader({ name: e.target.value })}
              />
            </label>
            <label className="row" style={{ gap: 6, fontSize: 12, alignItems: 'center' }}>
              <input
                type="checkbox"
                checked={data.isRepeatable === true}
                disabled={disabled}
                onChange={(e) => setHeader({ isRepeatable: e.target.checked || undefined })}
              />
              Repeatable
            </label>
          </div>

          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Description</span>
            <textarea
              value={data.description ?? ''}
              maxLength={2048}
              rows={2}
              disabled={disabled}
              onChange={(e) => setHeader({ description: e.target.value || undefined })}
              style={{ resize: 'vertical' }}
              placeholder="A short summary shown in the quest log."
            />
          </label>

          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Prereq quest ids (comma-separated)</span>
            <input
              value={idsToText(data.prereqQuestIds)}
              disabled={disabled}
              onChange={(e) => setHeader({
                prereqQuestIds: textToIds(e.target.value).length > 0
                  ? textToIds(e.target.value)
                  : undefined,
              })}
              placeholder="welcome, rat-trouble"
              style={{ fontFamily: 'var(--font-mono)' }}
            />
          </label>

          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Tags (comma-separated)</span>
            <input
              value={idsToText(data.tags)}
              disabled={disabled}
              onChange={(e) => setHeader({
                tags: textToIds(e.target.value).length > 0
                  ? textToIds(e.target.value)
                  : undefined,
              })}
              placeholder="main, side, tutorial"
            />
          </label>
        </div>
      </div>

      {/* ---- Rewards ---- */}
      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <div className="col" style={{ gap: 12 }}>
          <div className="row" style={{ alignItems: 'baseline' }}>
            <strong style={{ fontSize: 13 }}>Rewards</strong>
            <span className="muted" style={{ fontSize: 11 }}>
              Fire when the player completes any terminal step.
            </span>
          </div>

          <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
            <label className="col" style={{ gap: 2, fontSize: 12, minWidth: 100 }}>
              <span className="muted">XP</span>
              <input
                type="number"
                min={0}
                step={1}
                value={data.rewardXp ?? 0}
                disabled={disabled}
                onChange={(e) => {
                  const n = Math.max(0, Math.floor(Number(e.target.value)));
                  setHeader({ rewardXp: Number.isFinite(n) ? n : 0 });
                }}
                style={{ width: 100 }}
              />
            </label>
            <label className="col" style={{ gap: 2, fontSize: 12, flex: 1, minWidth: 200 }}>
              <span className="muted">Loot table id</span>
              <input
                value={data.rewardLootTableId ?? ''}
                disabled={disabled}
                onChange={(e) => setHeader({
                  rewardLootTableId: e.target.value || null,
                })}
                placeholder="e.g. rat-trouble-reward"
                style={{ fontFamily: 'var(--font-mono)' }}
              />
            </label>
          </div>

          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Bonus ids (comma-separated)</span>
            <input
              value={idsToText(data.rewardBonusIds)}
              disabled={disabled}
              onChange={(e) => setHeader({
                rewardBonusIds: textToIds(e.target.value).length > 0
                  ? textToIds(e.target.value)
                  : undefined,
              })}
              placeholder="strength-buff, speed-buff"
              style={{ fontFamily: 'var(--font-mono)' }}
            />
          </label>

          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Unlocks quest ids (comma-separated)</span>
            <input
              value={idsToText(data.rewardUnlocksQuestIds)}
              disabled={disabled}
              onChange={(e) => setHeader({
                rewardUnlocksQuestIds: textToIds(e.target.value).length > 0
                  ? textToIds(e.target.value)
                  : undefined,
              })}
              placeholder="the-locket, deeper-cellar"
              style={{ fontFamily: 'var(--font-mono)' }}
            />
          </label>
        </div>
      </div>
    </div>
  );
}

// -------------------------------------------------------------------------
// Custom node view
// -------------------------------------------------------------------------
interface QuestStepNodeData {
  step: QuestStep;
  terminal: boolean;
}

function QuestStepView({ data, selected }: NodeProps) {
  const { step, terminal } = data as unknown as QuestStepNodeData;
  return (
    <div
      style={{
        background: 'var(--color-bg-elev-1, #1c1f29)',
        border: `2px solid ${selected ? 'var(--color-accent, #6aa7ff)' : terminal ? 'var(--color-warning, #f5b73a)' : 'var(--color-border, #2a2e3a)'}`,
        borderRadius: 8,
        padding: 10,
        minWidth: 200,
        maxWidth: 240,
        color: 'var(--color-text, #e8e8ec)',
        boxShadow: selected ? '0 0 0 3px rgba(106, 167, 255, 0.25)' : undefined,
      }}
    >
      <Handle type="target" position={Position.Left} />
      <div style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 11 }}>
        <span style={{
          display: 'inline-block', padding: '1px 6px', borderRadius: 4,
          background: typeBg(step.type), color: '#0a0d12', fontWeight: 600,
        }}>
          {step.type}
        </span>
        {terminal && (
          <span style={{ marginLeft: 'auto', fontSize: 10, color: 'var(--color-warning, #f5b73a)', fontWeight: 600 }}>
            REWARDS
          </span>
        )}
      </div>
      <div style={{ marginTop: 6, fontSize: 12, lineHeight: 1.4, maxHeight: 64, overflow: 'hidden' }}>
        {step.description ? truncate(step.description, 100) : (step.targetId ?? <span className="muted">(no target)</span>)}
      </div>
      <div style={{ marginTop: 6, fontSize: 10, color: 'var(--color-text-muted, #8a8e9c)' }}>
        <code>{step.id}</code>
        {step.count && step.count > 1 && <span style={{ marginLeft: 8 }}>· ×{step.count}</span>}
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
  // FNV-1a 32-bit. Stable enough for a localStorage key.
  let h = 0x811c9dc5;
  for (let i = 0; i < s.length; i++) {
    h ^= s.charCodeAt(i);
    h = (h + ((h << 1) + (h << 4) + (h << 7) + (h << 8) + (h << 24))) >>> 0;
  }
  return h.toString(16);
}

function typeBg(t: string): string {
  switch (t) {
    case 'talkTo':   return '#8ad0ff';
    case 'kill':     return '#ff8a8a';
    case 'reach':    return '#a8d28a';
    case 'collect':  return '#ffc88a';
    case 'useSkill': return '#c79aff';
    case 'custom':   return '#9aa1b6';
    default:         return '#9aa1b6';
  }
}
