import { useMemo, useState } from 'react';
import type { EditorProps } from '../registry';
import { FieldRow } from '@arcade/components/forms/FieldRow';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import { EnvelopePicker } from '@arcade/components/refpicker/EnvelopePicker';
import {
  BUILTIN_BEHAVIORS,
  FACTIONS,
  MODEL_KINDS,
  REF_SLOTS,
  defaultEntityData,
  type EntityDefinitionData,
  type Faction,
  type ModelKind,
  type ModelRef,
  type RefSlot,
} from './types';

type TabKey = 'identity' | 'combat' | 'behavior' | 'drops';

const TABS: ReadonlyArray<{ key: TabKey; label: string }> = [
  { key: 'identity', label: 'Identity' },
  { key: 'combat', label: 'Combat' },
  { key: 'behavior', label: 'Behavior' },
  { key: 'drops', label: 'Drops & Dialogue' },
];

/**
 * Specialty editor for EntityDefinition. The kind is a junction — most of
 * its semantics live in references to OTHER kinds (StatDefinition, ClassDefinition,
 * LootTable, DialogueTree). RJSF would render four free-text "id" inputs and
 * leave the author to remember envelope ids; the value of the specialty editor
 * is its kind-filtered ref pickers.
 *
 * Layout: tabbed, four tabs.
 *   Identity  — displayName, faction, modelRef, tags
 *   Combat    — statBlockId, classId
 *   Behavior  — behaviorTree (ordered list of keys, with built-in suggestions)
 *               + behaviorConfig (free-form JSON editor)
 *   Drops &   — lootTableId, dialogueTreeId
 *   Dialogue
 *
 * Tabs are state-local — switching doesn't lose unsaved edits because the
 * underlying data object stays the parent's responsibility through onChange.
 */
export function EntityDefinitionEditor({ value, onChange, disabled, gameSlug }: EditorProps<unknown>) {
  const data: EntityDefinitionData = useMemo(() => coerce(value), [value]);
  const [tab, setTab] = useState<TabKey>('identity');

  const update = (patch: Partial<EntityDefinitionData>) => onChange({ ...data, ...patch });
  const updateModel = (patch: Partial<ModelRef>) =>
    update({ modelRef: { ...(data.modelRef ?? {}), ...patch } });

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ----- Tab strip ----- */}
      <div className="row" style={{ gap: 4 }}>
        {TABS.map((t) => {
          const active = tab === t.key;
          return (
            <button
              key={t.key}
              type="button"
              onClick={() => setTab(t.key)}
              style={{
                padding: '6px 14px',
                fontSize: 13,
                background: active ? 'var(--color-bg-elev-2)' : 'transparent',
                color: active ? 'var(--color-text)' : 'var(--color-text-muted)',
                borderColor: active ? 'var(--color-accent)' : 'var(--color-border)',
                borderStyle: 'solid',
                borderWidth: 1,
                borderRadius: 'var(--radius)',
                cursor: 'pointer',
              }}
            >
              {t.label}
            </button>
          );
        })}
      </div>

      {tab === 'identity' && <IdentityTab data={data} update={update} updateModel={updateModel} disabled={disabled} />}
      {tab === 'combat' && (
        <RefPickersTab
          data={data}
          update={update}
          slots={REF_SLOTS.filter((s) => s.field === 'statBlockId' || s.field === 'classId')}
          gameSlug={gameSlug}
          disabled={disabled}
        />
      )}
      {tab === 'behavior' && <BehaviorTab data={data} update={update} disabled={disabled} />}
      {tab === 'drops' && (
        <RefPickersTab
          data={data}
          update={update}
          slots={REF_SLOTS.filter((s) => s.field === 'lootTableId' || s.field === 'dialogueTreeId')}
          gameSlug={gameSlug}
          disabled={disabled}
        />
      )}
    </div>
  );
}

// ---- Tabs -----------------------------------------------------------------

interface SubProps {
  data: EntityDefinitionData;
  update: (patch: Partial<EntityDefinitionData>) => void;
  disabled?: boolean;
}

function IdentityTab({
  data, update, updateModel, disabled,
}: SubProps & { updateModel: (patch: Partial<ModelRef>) => void }) {
  const fieldId = useFieldIds();
  return (
    <div className="col" style={{ gap: 12 }}>
      <FieldRow htmlFor={fieldId('displayName')} label="Display name" required>
        <input
          id={fieldId('displayName')}
          type="text"
          maxLength={128}
          value={data.displayName}
          disabled={disabled}
          onChange={(e) => update({ displayName: e.target.value })}
          style={{ width: '100%' }}
        />
      </FieldRow>

      <FieldRow
        htmlFor={fieldId('faction')}
        label="Faction"
        required
        help={FACTIONS.find((f) => f.key === data.faction)?.help}
        helpId={fieldId('faction-help')}
      >
        <select
          id={fieldId('faction')}
          aria-describedby={fieldId('faction-help')}
          value={data.faction}
          disabled={disabled}
          onChange={(e) => update({ faction: e.target.value as Faction })}
        >
          {FACTIONS.map((f) => (
            <option key={f.key} value={f.key}>{f.label}</option>
          ))}
        </select>
      </FieldRow>

      <FieldRow label="Model ref">
        <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
          <input
            type="text"
            placeholder="Asset path or URL"
            value={data.modelRef?.path ?? ''}
            disabled={disabled}
            onChange={(e) => updateModel({ path: e.target.value })}
            style={{ flex: '1 1 240px' }}
          />
          <select
            value={data.modelRef?.kind ?? 'fbx'}
            disabled={disabled}
            onChange={(e) => updateModel({ kind: e.target.value as ModelKind })}
          >
            {MODEL_KINDS.map((m) => (
              <option key={m.key} value={m.key}>{m.label}</option>
            ))}
          </select>
        </div>
      </FieldRow>

      <FieldRow label="Tags">
        <TagsInput
          tags={data.tags ?? []}
          disabled={disabled}
          onChange={(next) => update({ tags: next })}
        />
      </FieldRow>
    </div>
  );
}

function RefPickersTab({
  data, update, slots, gameSlug, disabled,
}: SubProps & { slots: ReadonlyArray<RefSlot>; gameSlug?: string }) {
  if (!gameSlug) {
    // Cross-envelope picker requires a known game scope. Refuse gracefully.
    return (
      <div className="card">
        <span className="muted">
          ID references can't be edited until the entity is associated with a game.
        </span>
      </div>
    );
  }
  return (
    <div className="col" style={{ gap: 16 }}>
      {slots.map((slot) => {
        const current = data[slot.field] ?? null;
        return (
          <FieldRow key={slot.field} label={slot.label}>
            <div className="col" style={{ gap: 4 }}>
              <EnvelopePicker
                gameSlug={gameSlug}
                kind={slot.kind}
                value={current}
                disabled={disabled}
                onChange={(next) => update({ [slot.field]: next } as Partial<EntityDefinitionData>)}
                placeholder="-- none --"
              />
              <span className="muted" style={{ fontSize: 11 }}>{slot.help}</span>
            </div>
          </FieldRow>
        );
      })}
    </div>
  );
}

function BehaviorTab({ data, update, disabled }: SubProps) {
  const tree = data.behaviorTree ?? [];

  const setTree = (next: string[]) => update({ behaviorTree: next });

  const move = (i: number, dir: -1 | 1) => {
    const j = i + dir;
    if (j < 0 || j >= tree.length) return;
    const next = [...tree];
    [next[i], next[j]] = [next[j]!, next[i]!];
    setTree(next);
  };

  const remove = (i: number) => setTree(tree.filter((_, idx) => idx !== i));

  const add = (key: string) => {
    if (!key) return;
    setTree([...tree, key]);
  };

  return (
    <div className="col" style={{ gap: 16 }}>
      <FieldRow label="Behavior tree">
        <div className="col" style={{ gap: 8 }}>
          {tree.length === 0 && (
            <span className="muted" style={{ fontSize: 12 }}>
              No behaviors. The entity will spawn idle.
            </span>
          )}
          {tree.map((key, i) => (
            <div key={i} className="row" style={{ gap: 6, alignItems: 'center' }}>
              <input
                type="text"
                value={key}
                disabled={disabled}
                maxLength={64}
                onChange={(e) => {
                  const next = [...tree];
                  next[i] = e.target.value;
                  setTree(next);
                }}
                style={{ flex: 1, fontFamily: 'var(--font-mono)' }}
              />
              <button type="button" disabled={disabled || i === 0} onClick={() => move(i, -1)} title="Move up" aria-label="Move up">↑</button>
              <button type="button" disabled={disabled || i === tree.length - 1} onClick={() => move(i, 1)} title="Move down" aria-label="Move down">↓</button>
              <button type="button" disabled={disabled} onClick={() => remove(i)} title="Remove" aria-label="Remove">×</button>
            </div>
          ))}

          <div className="row" style={{ gap: 6, marginTop: 4 }}>
            <span className="muted" style={{ fontSize: 11, alignSelf: 'center' }}>Add built-in:</span>
            {BUILTIN_BEHAVIORS.map((b) => (
              <button
                key={b.key}
                type="button"
                disabled={disabled || tree.includes(b.key)}
                onClick={() => add(b.key)}
                title={b.description}
                style={{ fontSize: 12 }}
              >
                + {b.key}
              </button>
            ))}
            <button
              type="button"
              disabled={disabled}
              onClick={() => {
                const k = window.prompt('Custom behavior key (will be stored as "custom:<key>"):');
                if (k) add(`custom:${k.trim()}`);
              }}
              style={{ fontSize: 12 }}
            >
              + Custom…
            </button>
          </div>
        </div>
      </FieldRow>

      <FieldRow label="Behavior config">
        <div className="col" style={{ gap: 4 }}>
          <span className="muted" style={{ fontSize: 11 }}>
            Free-form JSON keyed by behavior name (e.g. <code>{'{"Patrol": { "waypoints": [...] }}'}</code>).
            The framework hands each behavior its slot at runtime; structure is per-behavior.
          </span>
          <BehaviorConfigEditor
            value={data.behaviorConfig ?? {}}
            disabled={disabled}
            onChange={(next) => update({ behaviorConfig: next })}
          />
        </div>
      </FieldRow>
    </div>
  );
}

// ---- behavior config editor ----
//
// The schema's behaviorConfig is `additionalProperties: true`, so the framework
// can't validate its shape per-behavior. Without per-behavior schemas we have
// two choices: render a generic key-value form, or expose a raw JSON textarea.
//
// We pick a key-value form for the top level (one row per behavior key) and
// a JSON textarea for each value. Top-level keys typically match a behavior
// name (e.g. "Patrol") so the form aligns with the user's mental model;
// value editing falls back to JSON because the value's shape is per-behavior
// and we have no schema for it.

interface BehaviorConfigEditorProps {
  value: Record<string, unknown>;
  onChange: (next: Record<string, unknown>) => void;
  disabled?: boolean;
}

function BehaviorConfigEditor({ value, onChange, disabled }: BehaviorConfigEditorProps) {
  const entries = Object.entries(value);
  const addKey = () => {
    const k = window.prompt('Behavior config key (typically a behavior name):');
    if (!k) return;
    if (k in value) {
      window.alert('Key already exists.');
      return;
    }
    onChange({ ...value, [k]: {} });
  };
  const removeKey = (k: string) => {
    const { [k]: _omit, ...rest } = value;
    void _omit;
    onChange(rest);
  };
  const updateKeyValue = (k: string, raw: string) => {
    try {
      const parsed = JSON.parse(raw);
      onChange({ ...value, [k]: parsed });
    } catch {
      // Invalid JSON during typing — store the raw text temporarily as a
      // string so the user doesn't lose work. Save will reject if it stays
      // bad, but the editor isn't the validator's mouthpiece.
      onChange({ ...value, [k]: raw });
    }
  };

  return (
    <div className="col" style={{ gap: 8 }}>
      {entries.length === 0 && <span className="muted" style={{ fontSize: 12 }}>(empty)</span>}
      {entries.map(([k, v]) => (
        <div key={k} className="col" style={{ gap: 4, padding: 8, border: '1px solid var(--color-border)', borderRadius: 'var(--radius)' }}>
          <div className="row" style={{ gap: 6, alignItems: 'center' }}>
            <strong style={{ fontFamily: 'var(--font-mono)', fontSize: 13 }}>{k}</strong>
            <span className="spacer" style={{ flex: 1 }} />
            <button type="button" disabled={disabled} onClick={() => removeKey(k)} title="Remove key" aria-label={`Remove config key ${k}`}>×</button>
          </div>
          <textarea
            value={typeof v === 'string' ? v : JSON.stringify(v, null, 2)}
            disabled={disabled}
            rows={Math.min(8, Math.max(2, JSON.stringify(v, null, 2).split('\n').length))}
            onChange={(e) => updateKeyValue(k, e.target.value)}
            style={{ width: '100%', fontFamily: 'var(--font-mono)', fontSize: 12 }}
          />
        </div>
      ))}
      <button type="button" disabled={disabled} onClick={addKey} style={{ alignSelf: 'flex-start' }}>
        + Add config key
      </button>
    </div>
  );
}

// ---- shared bits ----------------------------------------------------------

function TagsInput({ tags, disabled, onChange }: { tags: string[]; disabled?: boolean; onChange: (next: string[]) => void }) {
  const [draft, setDraft] = useState('');
  const commit = () => {
    const t = draft.trim();
    if (!t) return;
    if (tags.includes(t)) { setDraft(''); return; }
    onChange([...tags, t]);
    setDraft('');
  };
  const remove = (i: number) => onChange(tags.filter((_, idx) => idx !== i));
  return (
    <div className="col" style={{ gap: 6 }}>
      <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
        {tags.map((t, i) => (
          <span key={i} style={{
            padding: '2px 8px',
            background: 'var(--color-bg-elev-2)',
            border: '1px solid var(--color-border)',
            borderRadius: 'var(--radius)',
            fontSize: 12,
          }}>
            {t}
            <button type="button" disabled={disabled} onClick={() => remove(i)}
                    style={{ marginLeft: 6, fontSize: 11 }} aria-label={`Remove tag ${t}`}>×</button>
          </span>
        ))}
      </div>
      <div className="row" style={{ gap: 6 }}>
        <input
          type="text"
          value={draft}
          maxLength={64}
          disabled={disabled}
          onChange={(e) => setDraft(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === 'Enter') {
              e.preventDefault();
              commit();
            }
          }}
          placeholder="Add tag and press Enter"
          style={{ flex: '1 1 200px' }}
        />
        <button type="button" disabled={disabled || !draft.trim()} onClick={commit}>Add</button>
      </div>
    </div>
  );
}

// ---- coercion -------------------------------------------------------------

function coerce(input: unknown): EntityDefinitionData {
  const def = defaultEntityData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<EntityDefinitionData>;
  return {
    displayName: typeof v.displayName === 'string' ? v.displayName : def.displayName,
    faction: (FACTIONS.some((f) => f.key === v.faction) ? v.faction : def.faction) as Faction,
    modelRef: { ...(def.modelRef ?? {}), ...(v.modelRef ?? {}) },
    statBlockId: v.statBlockId ?? null,
    classId: v.classId ?? null,
    behaviorTree: Array.isArray(v.behaviorTree) ? v.behaviorTree.filter((s): s is string => typeof s === 'string') : [],
    behaviorConfig: typeof v.behaviorConfig === 'object' && v.behaviorConfig !== null
      ? (v.behaviorConfig as Record<string, unknown>)
      : {},
    lootTableId: v.lootTableId ?? null,
    dialogueTreeId: v.dialogueTreeId ?? null,
    tags: Array.isArray(v.tags) ? v.tags.filter((s): s is string => typeof s === 'string') : [],
  };
}
