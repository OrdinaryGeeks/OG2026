import { useCallback, useEffect, useMemo, useState } from 'react';
import type { EditorProps } from '../registry';
import {
  ACTION_MAPS, DEVICE_KINDS, SUGGESTED_ACTIONS,
} from './types';
import type { ActionMap, Binding, DeviceKind, InputProfileData } from './types';
import { keyboardEventToUnityPath } from './captureKey';

/**
 * Specialty editor for InputProfile envelopes.
 *
 * Layout:
 *   - Header row: deviceKind + actionMap selectors.
 *   - Bindings table: action / path / groups / row controls.
 *   - "Capture key…" mode for the path field — for keyboard-class devices,
 *     pressing any key writes the canonical Unity path.
 *
 * What this editor does NOT do:
 *   - Composite bindings (2D vectors with up/down/left/right parts) are
 *     listed but not graphically edited. The schema preserves them on
 *     round-trip; for now, edit the JSON directly via the generic editor
 *     if you need composite changes.
 *   - Gamepad/mouse capture. Browser APIs for these are inconsistent
 *     enough that auto-capture would be misleading. The path field is
 *     a free-text input, and the Unity binding-path syntax is in the
 *     placeholder text as a hint.
 */
export function InputProfileEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  const data: InputProfileData = useMemo(() => {
    const v = value as Partial<InputProfileData> | null | undefined;
    return {
      deviceKind: isDeviceKind(v?.deviceKind) ? v!.deviceKind! : 'keyboardMouse',
      actionMap: isActionMap(v?.actionMap) ? v!.actionMap : 'Player',
      bindings: Array.isArray(v?.bindings) ? (v!.bindings as Binding[]) : [],
    };
  }, [value]);

  const isKeyboardClass =
    data.deviceKind === 'keyboard' ||
    data.deviceKind === 'keyboardMouse';

  // Index of the row currently in capture mode, or null.
  const [captureRow, setCaptureRow] = useState<number | null>(null);

  // ---- Capture handler ----
  // When a row enters capture mode, hook a keydown listener at the document
  // level. The listener writes the canonical Unity path and exits capture.
  // Escape cancels without writing.
  useEffect(() => {
    if (captureRow === null) return;
    const handler = (ev: KeyboardEvent) => {
      ev.preventDefault();
      ev.stopPropagation();
      if (ev.key === 'Escape') {
        setCaptureRow(null);
        return;
      }
      const path = keyboardEventToUnityPath(ev);
      if (path) {
        const next = data.bindings.slice();
        const row = next[captureRow];
        if (row) {
          next[captureRow] = { ...row, path };
          updateBindings(next);
        }
      }
      setCaptureRow(null);
    };
    document.addEventListener('keydown', handler, { capture: true });
    return () => document.removeEventListener('keydown', handler, { capture: true });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [captureRow]);

  const updateBindings = useCallback((bindings: Binding[]) => {
    onChange({ ...data, bindings } satisfies InputProfileData);
  }, [data, onChange]);

  const setHeader = (patch: Partial<InputProfileData>) => {
    onChange({ ...data, ...patch } satisfies InputProfileData);
  };

  const addRow = () => {
    const used = new Set(data.bindings.map((b) => b.action));
    const suggested = SUGGESTED_ACTIONS.find((a) => !used.has(a)) ?? '';
    updateBindings([...data.bindings, { action: suggested, path: '' }]);
  };

  const removeRow = (index: number) => {
    updateBindings(data.bindings.filter((_, i) => i !== index));
  };

  const setRowField = <K extends keyof Binding>(index: number, field: K, val: Binding[K]) => {
    const next = data.bindings.slice();
    const row = next[index];
    if (!row) return;
    next[index] = { ...row, [field]: val };
    updateBindings(next);
  };

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ---- Header ---- */}
      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <div className="row" style={{ gap: 16, flexWrap: 'wrap', alignItems: 'baseline' }}>
          <label className="row" style={{ gap: 6, alignItems: 'baseline' }}>
            <span className="muted" style={{ fontSize: 12 }}>Device</span>
            <select
              value={data.deviceKind}
              disabled={disabled}
              onChange={(e) => setHeader({ deviceKind: e.target.value as DeviceKind })}
            >
              {DEVICE_KINDS.map((k) => (
                <option key={k} value={k}>{k}</option>
              ))}
            </select>
          </label>
          <label className="row" style={{ gap: 6, alignItems: 'baseline' }}>
            <span className="muted" style={{ fontSize: 12 }}>Action map</span>
            <select
              value={data.actionMap ?? 'Player'}
              disabled={disabled}
              onChange={(e) => setHeader({ actionMap: e.target.value as ActionMap })}
            >
              {ACTION_MAPS.map((m) => (
                <option key={m} value={m}>{m}</option>
              ))}
            </select>
          </label>
          <span className="muted" style={{ fontSize: 12, flex: 1 }}>
            {isKeyboardClass
              ? 'Click "Capture" on any row, then press a key to record its binding.'
              : 'Path is hand-typed for non-keyboard devices. Examples: <Gamepad>/buttonSouth, <Mouse>/leftButton.'}
          </span>
        </div>
      </div>

      {/* ---- Bindings table ---- */}
      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
          <thead>
            <tr style={{ textAlign: 'left', color: 'var(--color-text-muted)' }}>
              <th style={{ padding: '4px 8px', fontWeight: 500, width: '20%' }}>Action</th>
              <th style={{ padding: '4px 8px', fontWeight: 500, width: '40%' }}>Path</th>
              <th style={{ padding: '4px 8px', fontWeight: 500, width: '25%' }}>Groups</th>
              <th style={{ padding: '4px 8px', fontWeight: 500, width: '15%' }} />
            </tr>
          </thead>
          <tbody>
            {data.bindings.length === 0 && (
              <tr>
                <td colSpan={4} className="muted" style={{ padding: 12, textAlign: 'center', fontSize: 12 }}>
                  No bindings yet. Click "Add binding" below.
                </td>
              </tr>
            )}
            {data.bindings.map((b, i) => {
              const inCapture = captureRow === i;
              const isComposite = b.isComposite === true;
              return (
                <tr key={i} style={{ background: inCapture ? 'var(--color-bg-elev-1)' : undefined }}>
                  <td style={{ padding: '2px 8px' }}>
                    <input
                      type="text"
                      list={`actions-${i}`}
                      value={b.action}
                      placeholder="Jump"
                      disabled={disabled}
                      onChange={(e) => setRowField(i, 'action', e.target.value)}
                      style={{ width: '100%' }}
                    />
                    <datalist id={`actions-${i}`}>
                      {SUGGESTED_ACTIONS.map((a) => <option key={a} value={a} />)}
                    </datalist>
                  </td>
                  <td style={{ padding: '2px 8px' }}>
                    {isComposite ? (
                      <span className="muted" style={{ fontSize: 11 }}>
                        Composite: <code>{b.compositeName ?? '(unnamed)'}</code>
                        {' — '}
                        {b.compositeParts?.length ?? 0} parts
                      </span>
                    ) : (
                      <input
                        type="text"
                        value={inCapture ? '(press a key…)' : b.path}
                        placeholder="<Keyboard>/space"
                        disabled={disabled || inCapture}
                        onChange={(e) => setRowField(i, 'path', e.target.value)}
                        style={{ width: '100%', fontFamily: 'var(--font-mono)' }}
                      />
                    )}
                  </td>
                  <td style={{ padding: '2px 8px' }}>
                    <input
                      type="text"
                      value={b.groups ?? ''}
                      placeholder="Keyboard&Mouse"
                      disabled={disabled || isComposite}
                      onChange={(e) => setRowField(i, 'groups', e.target.value || undefined)}
                      style={{ width: '100%' }}
                    />
                  </td>
                  <td style={{ padding: '2px 8px' }}>
                    <div className="row" style={{ gap: 4, justifyContent: 'flex-end' }}>
                      {!isComposite && isKeyboardClass && (
                        <button
                          type="button"
                          disabled={disabled}
                          onClick={() => setCaptureRow(inCapture ? null : i)}
                          title={inCapture ? 'Press Esc to cancel' : 'Click then press a key to capture its path'}
                        >
                          {inCapture ? 'Cancel' : 'Capture'}
                        </button>
                      )}
                      <button
                        type="button"
                        onClick={() => removeRow(i)}
                        disabled={disabled}
                        title="Delete binding"
                        aria-label={`Delete binding ${i + 1}`}
                        style={{ padding: '2px 8px' }}
                      >
                        ×
                      </button>
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
        <div className="row" style={{ marginTop: 8 }}>
          <button type="button" onClick={addRow} disabled={disabled}>
            Add binding
          </button>
          <span className="muted" style={{ fontSize: 12 }}>
            {data.bindings.length} bindings
          </span>
        </div>
      </div>

      {/* ---- Footnotes ---- */}
      <div className="muted" style={{ fontSize: 11, lineHeight: 1.5 }}>
        Composite bindings (e.g. WASD as a 2D Vector) round-trip but aren't graphically edited here.
        For composite changes, switch to the generic editor or edit the JSON directly.
        See <a
          href="https://docs.unity3d.com/Packages/[email protected]/manual/Bindings.html"
          target="_blank"
          rel="noreferrer"
        >Unity Input System binding paths</a> for the full path syntax.
      </div>
    </div>
  );
}

// -----------------------------------------------------------------------
// Small type-narrowing helpers
// -----------------------------------------------------------------------

function isDeviceKind(v: unknown): v is DeviceKind {
  return typeof v === 'string' && (DEVICE_KINDS as readonly string[]).includes(v);
}
function isActionMap(v: unknown): v is ActionMap {
  return typeof v === 'string' && (ACTION_MAPS as readonly string[]).includes(v);
}
