import type { Anchor, HudWidget, WidgetKind } from './types';
import { ANCHORS, WIDGET_KINDS } from './types';

interface Props {
  widget: HudWidget;
  index: number;
  total: number;
  disabled: boolean;
  onChange: (next: HudWidget) => void;
  onDelete: () => void;
  onMoveUp: () => void;
  onMoveDown: () => void;
}

/**
 * Inspector for the selected widget.
 *
 * The anchor picker is a 3×3 grid of buttons matching the 9-zone enum —
 * clicking a cell sets the corresponding anchor. This is much faster than
 * a dropdown and matches the visual model on the canvas.
 */
export function WidgetInspector({
  widget, index, total, disabled, onChange, onDelete, onMoveUp, onMoveDown,
}: Props) {
  const setField = <K extends keyof HudWidget>(field: K, value: HudWidget[K]) => {
    onChange({ ...widget, [field]: value });
  };

  const setAnchor = (a: Anchor) => setField('anchor', a);
  const setOffset = (axis: 'x' | 'y', raw: string) => {
    const n = Number(raw);
    if (!Number.isFinite(n)) return;
    onChange({ ...widget, offset: { ...widget.offset, [axis]: n } });
  };
  const setSize = (axis: 'width' | 'height', raw: string) => {
    const n = Math.max(0, Number(raw));
    if (!Number.isFinite(n)) return;
    onChange({ ...widget, size: { ...widget.size, [axis]: n } });
  };

  const configText = widget.configJson ? JSON.stringify(widget.configJson, null, 2) : '';

  return (
    <div className="col" style={{ gap: 12 }}>
      <div className="row">
        <div className="col" style={{ gap: 2 }}>
          <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>
            Widget {index + 1} of {total}
          </div>
          <h3 style={{ margin: 0 }}>{widget.widgetKind}</h3>
        </div>
        <div className="spacer" />
        <button onClick={onMoveUp} disabled={disabled || index === 0} title="Move widget up in render order" aria-label="Move widget up in render order">↑</button>
        <button onClick={onMoveDown} disabled={disabled || index === total - 1} title="Move widget down" aria-label="Move widget down">↓</button>
        <button className="danger" onClick={onDelete} disabled={disabled} title="Delete widget">
          Delete
        </button>
      </div>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Kind</span>
        <select
          value={widget.widgetKind}
          disabled={disabled}
          onChange={(e) => setField('widgetKind', e.target.value as WidgetKind)}
        >
          {WIDGET_KINDS.map((k) => <option key={k} value={k}>{k}</option>)}
        </select>
      </label>

      <div className="col" style={{ gap: 4, fontSize: 12 }}>
        <span className="muted">Anchor</span>
        <div
          style={{
            display: 'grid',
            gridTemplateColumns: 'repeat(3, 1fr)',
            gap: 2,
            width: 156,
            border: '1px solid var(--color-border)',
            borderRadius: 4,
            padding: 2,
            background: 'var(--color-bg-elev-1)',
          }}
        >
          {ANCHORS.map((a) => {
            const sel = a === widget.anchor;
            return (
              <button
                key={a}
                type="button"
                onClick={() => setAnchor(a)}
                disabled={disabled}
                title={a}
                style={{
                  height: 32,
                  background: sel ? 'var(--color-accent)' : 'transparent',
                  color: sel ? '#0a0d12' : 'var(--color-text)',
                  border: 'none',
                  fontSize: 10,
                  cursor: disabled ? 'default' : 'pointer',
                  borderRadius: 2,
                }}
              >
                {anchorAbbrev(a)}
              </button>
            );
          })}
        </div>
        <span className="muted" style={{ fontSize: 11 }}>{widget.anchor}</span>
      </div>

      <div className="row" style={{ gap: 12 }}>
        <label className="col" style={{ gap: 2, fontSize: 12, flex: 1 }}>
          <span className="muted">Offset X</span>
          <input
            type="number"
            value={widget.offset.x}
            disabled={disabled}
            onChange={(e) => setOffset('x', e.target.value)}
          />
        </label>
        <label className="col" style={{ gap: 2, fontSize: 12, flex: 1 }}>
          <span className="muted">Offset Y</span>
          <input
            type="number"
            value={widget.offset.y}
            disabled={disabled}
            onChange={(e) => setOffset('y', e.target.value)}
          />
        </label>
      </div>

      <div className="row" style={{ gap: 12 }}>
        <label className="col" style={{ gap: 2, fontSize: 12, flex: 1 }}>
          <span className="muted">Width</span>
          <input
            type="number"
            min={0}
            value={widget.size.width}
            disabled={disabled}
            onChange={(e) => setSize('width', e.target.value)}
          />
        </label>
        <label className="col" style={{ gap: 2, fontSize: 12, flex: 1 }}>
          <span className="muted">Height</span>
          <input
            type="number"
            min={0}
            value={widget.size.height}
            disabled={disabled}
            onChange={(e) => setSize('height', e.target.value)}
          />
        </label>
      </div>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Visibility condition (optional)</span>
        <input
          value={widget.visibilityCondition ?? ''}
          disabled={disabled}
          placeholder="e.g. inCombat, hasQuest:foo"
          onChange={(e) => setField('visibilityCondition', e.target.value || undefined)}
          style={{ fontFamily: 'var(--font-mono)' }}
        />
      </label>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">configJson (free-form, widget-specific)</span>
        <textarea
          rows={5}
          value={configText}
          disabled={disabled}
          placeholder='{ "range": 30 }'
          onChange={(e) => {
            const raw = e.target.value;
            if (raw.trim() === '') {
              setField('configJson', undefined);
              return;
            }
            try {
              const parsed = JSON.parse(raw);
              if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) {
                setField('configJson', parsed as Record<string, unknown>);
              }
            } catch {
              // Invalid JSON mid-edit. We deliberately don't update state —
              // the user keeps typing; if they fix it, the next valid input
              // commits. The textarea shows what's saved, not what's typed,
              // so they may briefly see a mismatch with their typing — the
              // alternative (storing the raw string) means saving invalid
              // JSON to the envelope, which we definitely don't want.
            }
          }}
          style={{ resize: 'vertical', fontFamily: 'var(--font-mono)', fontSize: 12 }}
        />
        <span className="muted" style={{ fontSize: 11 }}>
          Examples: Radar → <code>{`{"range": 30, "zoom": 1}`}</code>, Hotbar → <code>{`{"slots": 8}`}</code>.
        </span>
      </label>
    </div>
  );
}

/**
 * 2-letter abbreviation for the 3×3 button labels. tL/tC/tR/mL/mC/mR/bL/bC/bR.
 */
function anchorAbbrev(a: Anchor): string {
  const v = a.startsWith('top') ? 't' : a.startsWith('middle') ? 'm' : 'b';
  const h = a.endsWith('Left') ? 'L' : a.endsWith('Center') ? 'C' : 'R';
  return v + h;
}
