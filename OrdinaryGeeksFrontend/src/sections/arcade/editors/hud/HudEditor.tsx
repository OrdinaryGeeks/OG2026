import { useMemo, useState } from 'react';
import type { EditorProps } from '../registry';
import type { CanvasResolution, HudData, HudWidget, WidgetKind } from './types';
import { WIDGET_KINDS } from './types';
import { HudCanvas } from './HudCanvas';
import { WidgetInspector } from './WidgetInspector';

const DEFAULT_CANVAS: CanvasResolution = { width: 1920, height: 1080 };

/**
 * Specialty editor for HudDefinition envelopes.
 *
 * Layout:
 *   - Top: canvasResolution input.
 *   - Middle: 3-column body. Left = widget list. Center = canvas preview
 *     with drag-to-move and corner-handle-resize. Right = inspector for
 *     the selected widget.
 *
 * Authoring shortcuts:
 *   - "+ Add" buttons for each widget kind in the left list.
 *   - Click a widget in the canvas or list to select it.
 *   - Drag the widget body in the canvas to move (offset auto-recomputed
 *     from the current anchor).
 *   - Drag the orange handle on the bottom-right of a selected widget to
 *     resize. Anchor stays fixed; offset adjusts.
 *
 * Limits / things deliberately not modeled:
 *   - No grid snapping. Real games use 8px or similar; nothing stops the
 *     author from setting offset=(8, 16) by hand.
 *   - No live data preview. We render colored rectangles, not actual
 *     widgets. That'd require Unity-side rendering and is out of scope.
 *   - No multi-select. One widget at a time.
 */
export function HudEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  const data: HudData = useMemo(() => {
    const v = (value as Partial<HudData> | null | undefined) ?? null;
    return {
      canvasResolution: v?.canvasResolution
        ? {
            width: positiveInt(v.canvasResolution.width, DEFAULT_CANVAS.width),
            height: positiveInt(v.canvasResolution.height, DEFAULT_CANVAS.height),
          }
        : { ...DEFAULT_CANVAS },
      widgets: Array.isArray(v?.widgets) ? (v!.widgets as HudWidget[]) : [],
    };
  }, [value]);

  const [selectedIndex, setSelectedIndex] = useState(0);
  const safeIndex = data.widgets.length > 0
    ? Math.min(selectedIndex, data.widgets.length - 1)
    : -1;

  const update = (next: HudData) => onChange(next as unknown);

  const setCanvas = (axis: 'width' | 'height', raw: string) => {
    const n = positiveInt(Number(raw), DEFAULT_CANVAS[axis]);
    update({
      ...data,
      canvasResolution: { ...(data.canvasResolution ?? DEFAULT_CANVAS), [axis]: n },
    });
  };

  const setWidgets = (widgets: HudWidget[]) => update({ ...data, widgets });

  const addWidget = (kind: WidgetKind) => {
    if (disabled) return;
    // Reasonable defaults per kind. Centered if there's nothing else.
    const defaults = defaultsForKind(kind);
    const next: HudWidget = {
      widgetKind: kind,
      anchor: defaults.anchor,
      offset: defaults.offset,
      size: defaults.size,
    };
    const arr = [...data.widgets, next];
    setWidgets(arr);
    setSelectedIndex(arr.length - 1);
  };

  const removeAt = (i: number) => {
    if (disabled) return;
    const arr = data.widgets.slice();
    arr.splice(i, 1);
    setWidgets(arr);
    setSelectedIndex(Math.max(0, i - 1));
  };

  const moveWidget = (i: number, dir: -1 | 1) => {
    const j = i + dir;
    if (j < 0 || j >= data.widgets.length) return;
    const arr = data.widgets.slice();
    const tmp = arr[i]!;
    arr[i] = arr[j]!;
    arr[j] = tmp;
    setWidgets(arr);
    setSelectedIndex(j);
  };

  const replaceAt = (i: number, next: HudWidget) => {
    const arr = data.widgets.slice();
    arr[i] = next;
    setWidgets(arr);
  };

  const canvas = data.canvasResolution ?? DEFAULT_CANVAS;
  const selected = safeIndex >= 0 ? data.widgets[safeIndex] : null;

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ---- Canvas resolution ---- */}
      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <div className="row" style={{ gap: 12, alignItems: 'baseline' }}>
          <strong style={{ fontSize: 13 }}>Canvas</strong>
          <label className="row" style={{ gap: 6, fontSize: 12, alignItems: 'baseline' }}>
            <span className="muted">Width</span>
            <input
              type="number" min={1} step={1}
              value={canvas.width}
              disabled={disabled}
              onChange={(e) => setCanvas('width', e.target.value)}
              style={{ width: 90 }}
            />
          </label>
          <label className="row" style={{ gap: 6, fontSize: 12, alignItems: 'baseline' }}>
            <span className="muted">Height</span>
            <input
              type="number" min={1} step={1}
              value={canvas.height}
              disabled={disabled}
              onChange={(e) => setCanvas('height', e.target.value)}
              style={{ width: 90 }}
            />
          </label>
          <span className="muted" style={{ fontSize: 11 }}>
            Reference resolution. Widget offsets/sizes are in these units.
          </span>
        </div>
      </div>

      {/* ---- Widget list / canvas / inspector ---- */}
      <div style={{ display: 'grid', gridTemplateColumns: '200px 1fr 320px', gap: 16, minHeight: 480 }}>
        {/* Widget list */}
        <div className="card" style={{ background: 'var(--color-bg-elev-2)', padding: 8, overflow: 'auto' }}>
          <div className="col" style={{ gap: 4 }}>
            <strong style={{ fontSize: 12 }}>Widgets</strong>
            {data.widgets.length === 0 && (
              <span className="muted" style={{ fontSize: 11, padding: 4 }}>
                No widgets. Use the buttons below to add one.
              </span>
            )}
            {data.widgets.map((w, i) => {
              const isSelected = i === safeIndex;
              return (
                <button
                  key={i}
                  type="button"
                  onClick={() => setSelectedIndex(i)}
                  style={{
                    textAlign: 'left',
                    padding: 6,
                    background: isSelected ? 'var(--color-bg-elev-1)' : 'transparent',
                    border: `1px solid ${isSelected ? 'var(--color-accent)' : 'transparent'}`,
                    borderRadius: 4,
                    color: 'inherit',
                    cursor: 'pointer',
                  }}
                >
                  <div style={{ fontSize: 12, fontWeight: isSelected ? 600 : 400 }}>
                    {w.widgetKind}
                  </div>
                  <div className="muted" style={{ fontSize: 10 }}>
                    {w.anchor} · {Math.round(w.size.width)}×{Math.round(w.size.height)}
                  </div>
                </button>
              );
            })}
            <hr style={{ width: '100%', borderColor: 'var(--color-border)', margin: '6px 0' }} />
            <strong style={{ fontSize: 11, color: 'var(--color-text-muted)' }}>Add widget</strong>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, 1fr)', gap: 4 }}>
              {WIDGET_KINDS.map((k) => (
                <button
                  key={k}
                  type="button"
                  onClick={() => addWidget(k)}
                  disabled={disabled}
                  style={{ fontSize: 11, padding: '4px 6px' }}
                >
                  + {k}
                </button>
              ))}
            </div>
          </div>
        </div>

        {/* Canvas */}
        <div className="card" style={{ background: 'var(--color-bg-elev-2)', padding: 8, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
          <HudCanvas
            widgets={data.widgets}
            canvas={canvas}
            selectedIndex={safeIndex}
            onSelect={setSelectedIndex}
            onChange={setWidgets}
            disabled={disabled}
          />
        </div>

        {/* Inspector */}
        <div className="card" style={{ overflow: 'auto' }}>
          {selected ? (
            <WidgetInspector
              widget={selected}
              index={safeIndex}
              total={data.widgets.length}
              disabled={disabled ?? false}
              onChange={(next) => replaceAt(safeIndex, next)}
              onDelete={() => removeAt(safeIndex)}
              onMoveUp={() => moveWidget(safeIndex, -1)}
              onMoveDown={() => moveWidget(safeIndex, 1)}
            />
          ) : (
            <div className="muted" style={{ fontSize: 12, padding: 8 }}>
              Select a widget on the canvas or in the list to edit it.
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

// -------------------------------------------------------------------------
// Helpers
// -------------------------------------------------------------------------

function positiveInt(n: number, fallback: number): number {
  if (!Number.isFinite(n)) return fallback;
  const v = Math.round(n);
  return v > 0 ? v : fallback;
}

interface KindDefaults {
  anchor: HudWidget['anchor'];
  offset: { x: number; y: number };
  size: { width: number; height: number };
}

/** Sensible starter values per widget kind. */
function defaultsForKind(kind: WidgetKind): KindDefaults {
  switch (kind) {
    case 'Health':
      return { anchor: 'topLeft', offset: { x: 24, y: 24 }, size: { width: 280, height: 32 } };
    case 'Resource':
      return { anchor: 'topLeft', offset: { x: 24, y: 64 }, size: { width: 280, height: 24 } };
    case 'Radar':
    case 'Minimap':
      return { anchor: 'topRight', offset: { x: 24, y: 24 }, size: { width: 256, height: 256 } };
    case 'Chat':
      return { anchor: 'bottomLeft', offset: { x: 24, y: 24 }, size: { width: 480, height: 200 } };
    case 'QuestLog':
      return { anchor: 'middleRight', offset: { x: 24, y: 0 }, size: { width: 320, height: 280 } };
    case 'Hotbar':
      return { anchor: 'bottomCenter', offset: { x: 0, y: 24 }, size: { width: 600, height: 72 } };
    case 'Custom':
      return { anchor: 'middleCenter', offset: { x: 0, y: 0 }, size: { width: 200, height: 100 } };
  }
}
