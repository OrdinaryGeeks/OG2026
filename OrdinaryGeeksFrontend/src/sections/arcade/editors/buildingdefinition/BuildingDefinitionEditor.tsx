import { useMemo, useRef, useState } from 'react';
import type { EditorProps } from '../registry';
import { FieldRow } from '@arcade/components/forms/FieldRow';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import {
  INTERACTABLE_KINDS,
  MODEL_KINDS,
  defaultBuildingData,
  defaultInteractable,
  type BuildingDefinitionData,
  type Footprint,
  type Interactable,
  type InteractableKind,
  type ModelKind,
  type ModelRef,
} from './types';
import { detectFbxFootprint, type DetectedFootprint } from './fbxDetection';

/**
 * Specialty editor for BuildingDefinition.
 *
 * What the custom UI buys over RJSF:
 *   - **Interactables list** — each entry is a positioned point with a
 *     `kind` discriminator. RJSF would render every config field always;
 *     the editor reveals only what's relevant per kind (triggerEventName
 *     for triggers, JSON config for everything but signs, a text field
 *     for signs).
 *   - **Footprint as a row of three numerics** (width, depth, height) is
 *     visually clearer than a nested object form.
 *   - **FBX detect-from-model** — the author can drop an FBX file and the
 *     editor reads its bounding box to populate width/depth/height. Lazy
 *     loaded; only pulls in three.js (~750KB) when the button is clicked.
 *   - **No game-scope refs here** — this kind doesn't reference other kinds.
 */
export function BuildingDefinitionEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  const data: BuildingDefinitionData = useMemo(() => coerce(value), [value]);
  const fieldId = useFieldIds();

  const update = (patch: Partial<BuildingDefinitionData>) => onChange({ ...data, ...patch });
  const updateModel = (patch: Partial<ModelRef>) =>
    update({ modelRef: { ...data.modelRef, ...patch } });
  const updateFootprint = (patch: Partial<Footprint>) =>
    update({ footprint: { ...data.footprint, ...patch } });

  const items = data.interactables ?? [];
  const updateItems = (next: Interactable[]) => update({ interactables: next });
  const setItem = (i: number, patch: Partial<Interactable>) => {
    const next = [...items];
    next[i] = { ...next[i]!, ...patch };
    updateItems(next);
  };

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ----- Identity / model / footprint ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Identity &amp; model</h3>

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

        <FieldRow htmlFor={fieldId('modelRefPath')} label="Model ref" required>
          <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
            <input
              id={fieldId('modelRefPath')}
              type="text"
              placeholder="Asset path or URL"
              value={data.modelRef.path ?? ''}
              disabled={disabled}
              onChange={(e) => updateModel({ path: e.target.value })}
              style={{ flex: '1 1 240px' }}
            />
            <select
              aria-label="Model kind"
              value={data.modelRef.kind ?? 'fbx'}
              disabled={disabled}
              onChange={(e) => updateModel({ kind: e.target.value as ModelKind })}
            >
              {MODEL_KINDS.map((m) => (
                <option key={m.key} value={m.key}>{m.label}</option>
              ))}
            </select>
          </div>
        </FieldRow>
      </div>

      <FbxFootprintCard
        footprint={data.footprint}
        disabled={disabled}
        onApply={(detected) => updateFootprint({
          width: round2(detected.width),
          depth: round2(detected.depth),
          height: round2(detected.height),
        })}
        onChange={updateFootprint}
      />

      {/* ----- Interactables ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Interactables</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          Local-space points the player can interact with. Coordinates are
          relative to the building's origin (the model's pivot).
        </span>

        {items.map((it, i) => {
          const kind = it.kind ?? 'custom';
          const meta = INTERACTABLE_KINDS.find((k) => k.key === kind);
          return (
            <div
              key={i}
              className="col"
              style={{
                gap: 8,
                padding: 10,
                border: '1px solid var(--color-border)',
                borderRadius: 'var(--radius)',
              }}
            >
              <div className="row" style={{ gap: 6, alignItems: 'center' }}>
                <input
                  type="text"
                  placeholder="id"
                  value={it.id}
                  disabled={disabled}
                  onChange={(e) => setItem(i, { id: e.target.value })}
                  style={{ flex: '1 1 140px', fontFamily: 'var(--font-mono)' }}
                />
                <span className="spacer" style={{ flex: 1 }} />
                <button type="button" disabled={disabled} onClick={() => updateItems(items.filter((_, idx) => idx !== i))} aria-label={`Remove interactable ${i + 1}`}>×</button>
              </div>

              <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
                <FieldRow label="x" style={{ flex: '0 0 90px' }}>
                  <input type="number" step={0.1} value={it.x} disabled={disabled}
                         onChange={(e) => setItem(i, { x: numOr(e.target.value, 0) })}
                         style={{ width: '100%' }} />
                </FieldRow>
                <FieldRow label="y" style={{ flex: '0 0 90px' }}>
                  <input type="number" step={0.1} value={it.y} disabled={disabled}
                         onChange={(e) => setItem(i, { y: numOr(e.target.value, 0) })}
                         style={{ width: '100%' }} />
                </FieldRow>
                <FieldRow label="z" style={{ flex: '0 0 90px' }}>
                  <input type="number" step={0.1} value={it.z} disabled={disabled}
                         onChange={(e) => setItem(i, { z: numOr(e.target.value, 0) })}
                         style={{ width: '100%' }} />
                </FieldRow>

                <FieldRow label="Kind" style={{ flex: '1 1 200px' }}>
                  <div className="col" style={{ gap: 4 }}>
                    <select
                      value={kind}
                      disabled={disabled}
                      onChange={(e) => {
                        const newKind = e.target.value as InteractableKind;
                        // Clear stale fields on kind change.
                        const cleaned: Interactable = { id: it.id, x: it.x, y: it.y, z: it.z, kind: newKind };
                        if (newKind === 'trigger') cleaned.triggerEventName = it.triggerEventName ?? '';
                        if (newKind !== 'sign')   cleaned.config = it.config ?? {};
                        else cleaned.config = it.config ?? { text: '' };
                        setItem(i, cleaned);
                      }}
                    >
                      {INTERACTABLE_KINDS.map((k) => (
                        <option key={k.key} value={k.key}>{k.label}</option>
                      ))}
                    </select>
                    <span className="muted" style={{ fontSize: 11 }}>{meta?.help}</span>
                  </div>
                </FieldRow>
              </div>

              {kind === 'trigger' && (
                <FieldRow label="Trigger event name">
                  <input
                    type="text"
                    value={it.triggerEventName ?? ''}
                    disabled={disabled}
                    onChange={(e) => setItem(i, { triggerEventName: e.target.value })}
                    placeholder="e.g. zone.entered.market"
                    style={{ width: '100%', fontFamily: 'var(--font-mono)' }}
                  />
                </FieldRow>
              )}

              {kind === 'sign' && (
                <FieldRow label="Sign text">
                  <textarea
                    rows={3}
                    value={typeof it.config?.text === 'string' ? it.config.text : ''}
                    disabled={disabled}
                    onChange={(e) => setItem(i, { config: { ...(it.config ?? {}), text: e.target.value } })}
                    style={{ width: '100%' }}
                  />
                </FieldRow>
              )}

              {kind !== 'sign' && (
                <FieldRow label="Config (JSON)">
                  <textarea
                    rows={3}
                    value={JSON.stringify(it.config ?? {}, null, 2)}
                    disabled={disabled}
                    onChange={(e) => {
                      try {
                        const parsed = JSON.parse(e.target.value);
                        if (typeof parsed === 'object' && parsed !== null) {
                          setItem(i, { config: parsed as Record<string, unknown> });
                        }
                      } catch { /* let user finish */ }
                    }}
                    style={{ width: '100%', fontFamily: 'var(--font-mono)', fontSize: 12 }}
                  />
                </FieldRow>
              )}
            </div>
          );
        })}

        <button
          type="button"
          disabled={disabled}
          onClick={() => updateItems([...items, defaultInteractable(items.length)])}
          style={{ alignSelf: 'flex-start' }}
        >
          + Add interactable
        </button>
      </div>
    </div>
  );
}


function numOr(raw: string, fallback: number): number {
  const v = Number.parseFloat(raw);
  return Number.isFinite(v) ? v : fallback;
}

function round2(v: number): number {
  return Math.round(v * 100) / 100;
}

// ---- FBX footprint card --------------------------------------------------
//
// File picker → lazy-loaded detection → confirmation → apply. State machine:
//   idle           → user clicks "Detect from FBX"
//   loading        → file picked, three.js + FBXLoader importing + parse running
//   confirming     → detection succeeded; modal shows results, user accepts/cancels
//   error          → detection failed; inline error with retry
// ---------------------------------------------------------------------------

interface FbxFootprintCardProps {
  footprint: Footprint;
  disabled?: boolean;
  onChange: (patch: Partial<Footprint>) => void;
  /** Called when the user accepts a detection result. */
  onApply: (detected: DetectedFootprint) => void;
}

type DetectionState =
  | { kind: 'idle' }
  | { kind: 'loading'; fileName: string }
  | { kind: 'confirming'; detected: DetectedFootprint; fileName: string }
  | { kind: 'error'; message: string };

function FbxFootprintCard({ footprint, disabled, onChange, onApply }: FbxFootprintCardProps) {
  const [state, setState] = useState<DetectionState>({ kind: 'idle' });
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const fieldId = useFieldIds();

  const onFile = async (file: File) => {
    setState({ kind: 'loading', fileName: file.name });
    try {
      const detected = await detectFbxFootprint(file);
      setState({ kind: 'confirming', detected, fileName: file.name });
    } catch (err) {
      setState({
        kind: 'error',
        message: err instanceof Error ? err.message : 'Detection failed.',
      });
    }
  };

  return (
    <div className="card col" style={{ gap: 12 }}>
      <div className="row" style={{ alignItems: 'center', gap: 8 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Footprint</h3>
        <span className="spacer" style={{ flex: 1 }} />
        <button
          type="button"
          disabled={disabled || state.kind === 'loading'}
          onClick={() => fileInputRef.current?.click()}
          title="Read width / depth / height from an FBX file's bounding box."
        >
          {state.kind === 'loading' ? 'Detecting…' : 'Detect from FBX…'}
        </button>
        <input
          ref={fileInputRef}
          type="file"
          accept=".fbx,application/octet-stream"
          style={{ display: 'none' }}
          onChange={(e) => {
            const f = e.target.files?.[0];
            // Reset the input so picking the same file twice still triggers onChange.
            e.target.value = '';
            if (f) void onFile(f);
          }}
        />
      </div>

      <span className="muted" style={{ fontSize: 11 }}>
        World-space dimensions of the building's footprint, in meters. Used
        by WorldBuilder for placement validation and collision generation,
        and by the visual placement editor to draw the building's outline at
        the correct size. <strong>"Detect from FBX"</strong> reads the model's
        bounding box and proposes width / depth / height — review before
        applying.
      </span>

      {state.kind === 'loading' && (
        <span className="muted" style={{ fontSize: 12 }}>
          Loading three.js + FBXLoader and parsing <code>{state.fileName}</code>…
          (first detection in a session takes a moment as the libraries load.)
        </span>
      )}
      {state.kind === 'error' && (
        <div className="col" style={{ gap: 6 }}>
          <span style={{ color: 'var(--color-warning)', fontSize: 12 }}>{state.message}</span>
          <button
            type="button"
            style={{ alignSelf: 'flex-start' }}
            onClick={() => setState({ kind: 'idle' })}
          >
            Dismiss
          </button>
        </div>
      )}
      {state.kind === 'confirming' && (
        <DetectionConfirmModal
          detected={state.detected}
          fileName={state.fileName}
          current={footprint}
          onApply={() => {
            onApply(state.detected);
            setState({ kind: 'idle' });
          }}
          onCancel={() => setState({ kind: 'idle' })}
        />
      )}

      <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
        <FieldRow htmlFor={fieldId('width')} label="Width" required style={{ flex: '0 0 120px' }}>
          <input
            id={fieldId('width')}
            type="number" min={0} step={0.5}
            value={footprint.width}
            disabled={disabled}
            onChange={(e) => onChange({ width: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
        <FieldRow htmlFor={fieldId('depth')} label="Depth" required style={{ flex: '0 0 120px' }}>
          <input
            id={fieldId('depth')}
            type="number" min={0} step={0.5}
            value={footprint.depth}
            disabled={disabled}
            onChange={(e) => onChange({ depth: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
        <FieldRow htmlFor={fieldId('height')} label="Height" style={{ flex: '0 0 120px' }}>
          <input
            id={fieldId('height')}
            type="number" min={0} step={0.5}
            value={footprint.height ?? 0}
            disabled={disabled}
            onChange={(e) => onChange({ height: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
      </div>
    </div>
  );
}

interface DetectionConfirmModalProps {
  detected: DetectedFootprint;
  fileName: string;
  current: Footprint;
  onApply: () => void;
  onCancel: () => void;
}

/**
 * Modal-ish card (inline, not a true overlay — keeps the form context visible).
 * Shows the detected dimensions next to the current values, plus a heads-up
 * about up-axis interpretation. The "Apply" button writes; "Cancel" discards.
 */
function DetectionConfirmModal({
  detected, fileName, current, onApply, onCancel,
}: DetectionConfirmModalProps) {
  const dims = [
    { label: 'Width  (X)', detected: detected.width,  current: current.width  },
    { label: 'Depth  (Z)', detected: detected.depth,  current: current.depth  },
    { label: 'Height (Y)', detected: detected.height, current: current.height ?? 0 },
  ];
  const looksWrong =
    detected.width <= 0 || detected.depth <= 0 || detected.height <= 0
    || detected.triangleCount === 0;
  return (
    <div
      className="col"
      style={{
        gap: 10,
        padding: 12,
        background: 'var(--color-bg-elev-2)',
        border: '1px solid var(--color-accent)',
        borderRadius: 'var(--radius)',
      }}
    >
      <div className="row" style={{ alignItems: 'center', gap: 8 }}>
        <strong style={{ fontSize: 13 }}>Detected dimensions for {fileName}</strong>
        <span className="spacer" style={{ flex: 1 }} />
        <span className="muted" style={{ fontSize: 11 }}>
          {detected.triangleCount.toLocaleString()} triangles
        </span>
      </div>

      <table style={{ fontSize: 12, width: '100%' }}>
        <thead>
          <tr>
            <th style={{ textAlign: 'left' }}>Field</th>
            <th style={{ textAlign: 'right', paddingRight: 8 }}>Current</th>
            <th style={{ textAlign: 'right', paddingRight: 8 }}>Detected</th>
            <th style={{ textAlign: 'right' }}>Δ</th>
          </tr>
        </thead>
        <tbody>
          {dims.map((d) => {
            const delta = d.detected - d.current;
            return (
              <tr key={d.label}>
                <td style={{ fontFamily: 'var(--font-mono)' }}>{d.label}</td>
                <td style={{ textAlign: 'right', paddingRight: 8 }}>{d.current.toFixed(2)}</td>
                <td style={{ textAlign: 'right', paddingRight: 8, fontWeight: 600 }}>{d.detected.toFixed(2)}</td>
                <td style={{ textAlign: 'right', color: 'var(--color-text-muted)' }}>
                  {delta >= 0 ? '+' : ''}{delta.toFixed(2)}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>

      <span className="muted" style={{ fontSize: 11 }}>
        Pivot offset: ({detected.pivotOffset.x.toFixed(2)},{' '}
        {detected.pivotOffset.y.toFixed(2)},{' '}
        {detected.pivotOffset.z.toFixed(2)}). A non-zero pivot offset means
        the model isn't centred on its origin — placements will appear
        offset by these amounts in-game.
      </span>
      <span className="muted" style={{ fontSize: 11 }}>
        <strong>Up-axis note.</strong> FBXLoader normalizes the source FBX to
        Y-up regardless of the file's recorded up-axis. Width / depth / height
        here correspond to the loaded scene's X / Z / Y, which matches
        BuildingDefinition.footprint's convention. If the model looks
        90°-tilted in-game after applying these dimensions, your source FBX
        was recorded as Z-up but exported with a Y-up flag (or vice versa) —
        re-export from your DCC tool with the correct up-axis.
      </span>
      {looksWrong && (
        <span style={{ color: 'var(--color-warning)', fontSize: 11 }}>
          ⚠ Detected zero triangles or zero-size dimensions. The FBX may be an
          empty group, or animation-only. Detection cannot proceed.
        </span>
      )}

      <div className="row" style={{ gap: 8, justifyContent: 'flex-end' }}>
        <button type="button" onClick={onCancel}>Cancel</button>
        <button
          type="button"
          disabled={looksWrong}
          onClick={onApply}
          style={{
            background: looksWrong ? undefined : 'var(--color-accent)',
            color: looksWrong ? undefined : '#fff',
            borderColor: looksWrong ? undefined : 'var(--color-accent)',
          }}
        >
          Apply detected dimensions
        </button>
      </div>
    </div>
  );
}

// ---- coercion ----

function coerce(input: unknown): BuildingDefinitionData {
  const def = defaultBuildingData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<BuildingDefinitionData>;

  const fp = (typeof v.footprint === 'object' && v.footprint !== null) ? v.footprint : def.footprint;

  const items: Interactable[] = Array.isArray(v.interactables)
    ? v.interactables
        .filter((it): it is Interactable =>
          typeof it === 'object' && it !== null
          && typeof (it as Interactable).id === 'string'
          && typeof (it as Interactable).x === 'number'
          && typeof (it as Interactable).y === 'number'
          && typeof (it as Interactable).z === 'number')
        .map((it) => ({
          id: it.id,
          x: it.x,
          y: it.y,
          z: it.z,
          kind: INTERACTABLE_KINDS.some((k) => k.key === it.kind) ? (it.kind as InteractableKind) : undefined,
          triggerEventName: typeof it.triggerEventName === 'string' ? it.triggerEventName : undefined,
          config: typeof it.config === 'object' && it.config !== null ? it.config : undefined,
        }))
    : [];

  return {
    displayName: typeof v.displayName === 'string' ? v.displayName : def.displayName,
    modelRef: { ...def.modelRef, ...(v.modelRef ?? {}) },
    footprint: {
      width: typeof fp.width === 'number' ? fp.width : def.footprint.width,
      depth: typeof fp.depth === 'number' ? fp.depth : def.footprint.depth,
      height: typeof fp.height === 'number' ? fp.height : undefined,
    },
    interactables: items,
  };
}
