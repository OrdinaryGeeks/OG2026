import { useMemo } from 'react';
import type { EditorProps } from '../registry';
import type { LootTableData, LootEntry } from './types';
import { computeStats } from './computeStats';
import { EnvelopePicker } from '@arcade/components/refpicker/EnvelopePicker';
import { SimulationPanel } from './SimulationPanel';

/**
 * Specialty editor for LootTable envelopes.
 *
 * Layout:
 *   - rolls.{min,max} pair at the top — the "how many times this fires per drop event."
 *   - Entries grid — rows of {weight, drops (item|table picker), qty range, conditions}.
 *   - Per-entry probability and expected-per-roll readouts updated live as you edit.
 *   - Simulator at the bottom — runs the same algorithm the runtime uses.
 *
 * The editor preserves the schema invariants:
 *   - At least one entry (we never allow deletion of the last row).
 *   - Each entry has an itemRef OR a tableRef (or neither — the schema allows
 *     "weight only" as a no-op, but the entry won't drop anything; the simulator
 *     surfaces this).
 */
export function LootEditor({ value, onChange, disabled, gameSlug }: EditorProps<unknown>) {
  // Coerce + normalize incoming data so the editor never NPEs on a fresh envelope.
  const data: LootTableData = useMemo(() => {
    const v = value as Partial<LootTableData> | null | undefined;
    if (!v) return { rolls: { min: 1, max: 1 }, entries: [{ weight: 1, itemRef: '', minQty: 1, maxQty: 1 }] };
    return {
      rolls: {
        min: Math.max(0, Math.floor(v.rolls?.min ?? 1)),
        max: Math.max(0, Math.floor(v.rolls?.max ?? 1)),
      },
      entries: Array.isArray(v.entries) && v.entries.length > 0
        ? (v.entries as LootEntry[])
        : [{ weight: 1, itemRef: '', minQty: 1, maxQty: 1 }],
    };
  }, [value]);

  // We don't have the envelope id in props, but a stable identity for cycle
  // detection in the simulator helps. Use a synthetic placeholder — a real
  // self-reference cycle in a NEW unsaved table is hard to construct anyway
  // (you'd need the new id, which doesn't exist yet).
  const tableEnvelopeId = '__current__';

  const stats = useMemo(() => computeStats(data.entries), [data.entries]);

  const update = (next: LootTableData) => onChange(next as unknown);

  const setRolls = (key: 'min' | 'max', n: number) => {
    const clean = Math.max(0, Math.floor(n) || 0);
    update({ ...data, rolls: { ...data.rolls, [key]: clean } });
  };

  const updateEntry = (i: number, patch: Partial<LootEntry>) => {
    const next = data.entries.slice();
    next[i] = { ...next[i]!, ...patch };
    update({ ...data, entries: next });
  };

  const addEntry = () => {
    update({
      ...data,
      entries: [...data.entries, { weight: 1, itemRef: '', minQty: 1, maxQty: 1 }],
    });
  };

  const removeEntry = (i: number) => {
    if (data.entries.length <= 1) return; // schema requires minItems: 1
    const next = data.entries.slice();
    next.splice(i, 1);
    update({ ...data, entries: next });
  };

  const moveEntry = (i: number, dir: -1 | 1) => {
    const j = i + dir;
    if (j < 0 || j >= data.entries.length) return;
    const next = data.entries.slice();
    [next[i], next[j]] = [next[j]!, next[i]!];
    update({ ...data, entries: next });
  };

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ---- Rolls ---- */}
      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <div className="row" style={{ alignItems: 'baseline', gap: 8 }}>
          <strong>Rolls per drop event</strong>
          <span className="muted" style={{ fontSize: 12 }}>
            How many independent picks this table makes when it fires.
          </span>
        </div>
        <div className="row" style={{ marginTop: 8, gap: 12 }}>
          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">min</span>
            <input
              type="number"
              min={0}
              value={data.rolls.min}
              onChange={(e) => setRolls('min', Number(e.target.value))}
              disabled={disabled}
              style={{ width: 80 }}
            />
          </label>
          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">max</span>
            <input
              type="number"
              min={0}
              value={data.rolls.max}
              onChange={(e) => setRolls('max', Number(e.target.value))}
              disabled={disabled}
              style={{ width: 80 }}
            />
          </label>
          {data.rolls.max < data.rolls.min && (
            <span style={{ color: 'var(--color-accent)', fontSize: 12, alignSelf: 'center' }}>
              max &lt; min — values will be swapped at roll time
            </span>
          )}
        </div>
      </div>

      {/* ---- Entries ---- */}
      <div className="col" style={{ gap: 8 }}>
        <div className="row">
          <strong>Entries</strong>
          <span className="muted" style={{ fontSize: 12 }}>
            ({data.entries.length})
          </span>
          <div className="spacer" />
          <button onClick={addEntry} disabled={disabled}>+ Add entry</button>
        </div>

        <div className="col" style={{ gap: 6 }}>
          {data.entries.map((e, i) => (
            <EntryRow
              key={i}
              entry={e}
              stats={stats[i]!}
              gameSlug={gameSlug ?? ''}
              tableEnvelopeId={tableEnvelopeId}
              disabled={disabled ?? false}
              canDelete={data.entries.length > 1}
              isFirst={i === 0}
              isLast={i === data.entries.length - 1}
              onChange={(patch) => updateEntry(i, patch)}
              onMoveUp={() => moveEntry(i, -1)}
              onMoveDown={() => moveEntry(i, 1)}
              onRemove={() => removeEntry(i)}
            />
          ))}
        </div>
      </div>

      {/* ---- Simulator ---- */}
      {gameSlug && (
        <SimulationPanel table={data} tableEnvelopeId={tableEnvelopeId} gameSlug={gameSlug} />
      )}
    </div>
  );
}

// ----------------------------------------------------------------------------
// EntryRow
// ----------------------------------------------------------------------------
interface EntryRowProps {
  entry: LootEntry;
  stats: { probability: number; expectedQty: number; expectedPerRoll: number };
  gameSlug: string;
  tableEnvelopeId: string;
  disabled: boolean;
  canDelete: boolean;
  isFirst: boolean;
  isLast: boolean;
  onChange: (patch: Partial<LootEntry>) => void;
  onMoveUp: () => void;
  onMoveDown: () => void;
  onRemove: () => void;
}

function EntryRow({
  entry, stats, gameSlug, tableEnvelopeId, disabled,
  canDelete, isFirst, isLast,
  onChange, onMoveUp, onMoveDown, onRemove,
}: EntryRowProps) {
  // Drop mode: which picker to show. Persist as a UI-only flag derived from
  // the entry's existing fields. If neither is set, default to 'item' on
  // the assumption that's the more common authoring case.
  const dropMode: 'item' | 'table' = entry.tableRef ? 'table' : 'item';

  const switchToItem = () => onChange({ tableRef: null, itemRef: entry.itemRef ?? '' });
  const switchToTable = () => onChange({ itemRef: null, tableRef: entry.tableRef ?? '' });

  return (
    <div className="card" style={{ background: 'var(--color-bg-elev-2)', padding: 10, gap: 8 }}>
      <div className="row" style={{ gap: 8, alignItems: 'flex-start', flexWrap: 'wrap' }}>
        {/* Weight */}
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Weight</span>
          <input
            type="number"
            min={0}
            step={0.5}
            value={entry.weight}
            onChange={(ev) => onChange({ weight: Math.max(0, Number(ev.target.value) || 0) })}
            disabled={disabled}
            style={{ width: 90 }}
          />
        </label>

        {/* Drops */}
        <div className="col" style={{ gap: 2, fontSize: 12, minWidth: 260 }}>
          <span className="muted">Drops</span>
          <div className="row" style={{ gap: 4 }}>
            <select
              value={dropMode}
              onChange={(e) => (e.target.value === 'item' ? switchToItem() : switchToTable())}
              disabled={disabled}
              style={{ width: 84 }}
            >
              <option value="item">item</option>
              <option value="table">table</option>
            </select>
            {dropMode === 'item' ? (
              <EnvelopePicker
                gameSlug={gameSlug}
                kind="ItemDefinition"
                value={entry.itemRef ?? null}
                onChange={(v) => onChange({ itemRef: v })}
                disabled={disabled || !gameSlug}
                placeholder="-- pick an item --"
              />
            ) : (
              <EnvelopePicker
                gameSlug={gameSlug}
                kind="LootTable"
                value={entry.tableRef ?? null}
                onChange={(v) => onChange({ tableRef: v })}
                disabled={disabled || !gameSlug}
                placeholder="-- pick a table --"
                exclude={new Set([tableEnvelopeId])}
              />
            )}
          </div>
        </div>

        {/* Quantity (item-only) */}
        {dropMode === 'item' && (
          <div className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Qty</span>
            <div className="row" style={{ gap: 4, alignItems: 'center' }}>
              <input
                type="number"
                min={0}
                value={entry.minQty ?? 1}
                onChange={(ev) => onChange({ minQty: Math.max(0, Number(ev.target.value) || 0) })}
                disabled={disabled}
                style={{ width: 64 }}
              />
              <span className="muted">..</span>
              <input
                type="number"
                min={0}
                value={entry.maxQty ?? 1}
                onChange={(ev) => onChange({ maxQty: Math.max(0, Number(ev.target.value) || 0) })}
                disabled={disabled}
                style={{ width: 64 }}
              />
            </div>
          </div>
        )}

        {/* Stats readout */}
        <div className="col" style={{ gap: 2, fontSize: 11, marginLeft: 'auto', textAlign: 'right' }}>
          <span className="muted">Per-roll probability</span>
          <span style={{ fontWeight: 600 }}>
            {(stats.probability * 100).toFixed(stats.probability < 0.01 && stats.probability > 0 ? 3 : 1)}%
          </span>
          {dropMode === 'item' && stats.expectedPerRoll > 0 && (
            <span className="muted" style={{ fontSize: 10 }}>
              ≈ {stats.expectedPerRoll.toFixed(2)} drops/roll
            </span>
          )}
        </div>

        {/* Row actions */}
        <div className="col" style={{ gap: 2 }}>
          <button onClick={onMoveUp} disabled={disabled || isFirst} aria-label="Move up" title="Move up">↑</button>
          <button onClick={onMoveDown} disabled={disabled || isLast} aria-label="Move down" title="Move down">↓</button>
        </div>
        <button
          className="danger"
          onClick={onRemove}
          disabled={disabled || !canDelete}
          aria-label="Remove entry"
          title={canDelete ? 'Remove entry' : 'At least one entry is required'}
        >
          ×
        </button>
      </div>

      {/* Conditions */}
      <ConditionsEditor
        value={entry.conditions ?? []}
        disabled={disabled}
        onChange={(next) => onChange({ conditions: next.length === 0 ? undefined : next })}
      />
    </div>
  );
}

// ----------------------------------------------------------------------------
// ConditionsEditor — list of free-form predicate strings
// ----------------------------------------------------------------------------
interface ConditionsProps {
  value: string[];
  disabled: boolean;
  onChange: (next: string[]) => void;
}

function ConditionsEditor({ value, disabled, onChange }: ConditionsProps) {
  return (
    <div className="col" style={{ gap: 4, fontSize: 12 }}>
      <span className="muted">
        Conditions <span style={{ opacity: 0.7 }}>(free-form predicates the game evaluates, e.g. <code>questActive:foo</code>)</span>
      </span>
      <div className="row" style={{ gap: 4, flexWrap: 'wrap', alignItems: 'center' }}>
        {value.map((c, i) => (
          <span
            key={i}
            className="row"
            style={{
              gap: 4,
              padding: '2px 8px',
              background: 'var(--color-bg-elev-1)',
              border: '1px solid var(--color-border, #2a2e3a)',
              borderRadius: 4,
              alignItems: 'center',
            }}
          >
            <code style={{ fontSize: 11 }}>{c}</code>
            <button
              onClick={() => onChange(value.filter((_, j) => j !== i))}
              disabled={disabled}
              aria-label={`Remove condition ${c}`}
              style={{ padding: 0, background: 'transparent', border: 'none', cursor: 'pointer', fontSize: 14 }}
            >
              ×
            </button>
          </span>
        ))}
        <input
          type="text"
          placeholder="add condition + Enter"
          disabled={disabled}
          onKeyDown={(e) => {
            if (e.key !== 'Enter') return;
            const v = (e.target as HTMLInputElement).value.trim();
            if (!v) return;
            e.preventDefault();
            onChange([...value, v]);
            (e.target as HTMLInputElement).value = '';
          }}
          style={{ minWidth: 180, fontSize: 12 }}
        />
      </div>
    </div>
  );
}
