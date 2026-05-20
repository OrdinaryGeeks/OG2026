import { useCallback, useMemo, useRef, useState } from 'react';
import type { CanvasResolution, HudWidget } from './types';
import { offsetForTopLeft, widgetTopLeft } from './types';

interface Props {
  widgets: HudWidget[];
  canvas: CanvasResolution;
  selectedIndex: number;
  onSelect: (index: number) => void;
  onChange: (next: HudWidget[]) => void;
  disabled?: boolean;
  /** Display dimensions of the SVG viewport. Default 720×405 (16:9). */
  viewW?: number;
  viewH?: number;
}

interface DragState {
  index: number;
  mode: 'move' | 'resize';
  /** Starting top-left of the widget in canvas px (for moves). */
  startX: number;
  startY: number;
  /** Starting size (for resizes). */
  startW: number;
  startH: number;
  /** Cursor canvas-px on mousedown. */
  cursorStartX: number;
  cursorStartY: number;
}

const HANDLE_SIZE = 8;          // SVG-px size of the resize square
const MIN_WIDGET_SIZE = 20;     // minimum size after a resize, canvas-px

/**
 * Canvas-style HUD preview with drag-to-move and corner-handle-to-resize.
 *
 * Coordinate model:
 *   - Canvas-space: `canvas.width × canvas.height` (default 1920×1080).
 *   - SVG/view-space: viewW × viewH on screen, via `viewBox`.
 * Every widget renders at its top-left in canvas-space; the SVG's viewBox
 * does the scaling. screenToCanvas uses getScreenCTM().inverse() so the
 * math survives CSS transforms or HiDPI.
 *
 * Anchor lines are drawn faintly so authors can see why a widget snapped
 * to where it did. The widget's own anchor point is highlighted.
 */
export function HudCanvas({
  widgets, canvas, selectedIndex, onSelect, onChange,
  disabled = false, viewW = 720, viewH = 405,
}: Props) {
  const svgRef = useRef<SVGSVGElement | null>(null);
  const [drag, setDrag] = useState<DragState | null>(null);

  /** Convert screen px (clientX/Y) to canvas-space px. */
  const screenToCanvas = useCallback((cx: number, cy: number): { x: number; y: number } | null => {
    const svg = svgRef.current;
    if (!svg) return null;
    const ctm = svg.getScreenCTM();
    if (!ctm) return null;
    const pt = svg.createSVGPoint();
    pt.x = cx; pt.y = cy;
    return pt.matrixTransform(ctm.inverse());
  }, []);

  // ---- handlers ----

  const onWidgetMouseDown = (e: React.MouseEvent<SVGRectElement>, i: number) => {
    if (disabled) return;
    e.preventDefault();
    e.stopPropagation();
    onSelect(i);
    const w = widgets[i]!;
    const tl = widgetTopLeft(w, canvas);
    const cur = screenToCanvas(e.clientX, e.clientY);
    if (!cur) return;
    setDrag({
      index: i, mode: 'move',
      startX: tl.x, startY: tl.y,
      startW: w.size.width, startH: w.size.height,
      cursorStartX: cur.x, cursorStartY: cur.y,
    });
  };

  const onResizeMouseDown = (e: React.MouseEvent<SVGRectElement>, i: number) => {
    if (disabled) return;
    e.preventDefault();
    e.stopPropagation();
    onSelect(i);
    const w = widgets[i]!;
    const tl = widgetTopLeft(w, canvas);
    const cur = screenToCanvas(e.clientX, e.clientY);
    if (!cur) return;
    setDrag({
      index: i, mode: 'resize',
      startX: tl.x, startY: tl.y,
      startW: w.size.width, startH: w.size.height,
      cursorStartX: cur.x, cursorStartY: cur.y,
    });
  };

  const onMouseMove = (e: React.MouseEvent<SVGSVGElement>) => {
    if (!drag) return;
    const cur = screenToCanvas(e.clientX, e.clientY);
    if (!cur) return;
    const dx = cur.x - drag.cursorStartX;
    const dy = cur.y - drag.cursorStartY;
    const w = widgets[drag.index];
    if (!w) return;
    const next = widgets.slice();
    if (drag.mode === 'move') {
      const newTl = {
        x: clamp(drag.startX + dx, -1000, canvas.width + 1000),
        y: clamp(drag.startY + dy, -1000, canvas.height + 1000),
      };
      next[drag.index] = {
        ...w,
        offset: offsetForTopLeft(newTl, w.size, w.anchor, canvas),
      };
    } else {
      // resize from bottom-right corner — preserve top-left, grow size.
      const newW = Math.max(MIN_WIDGET_SIZE, drag.startW + dx);
      const newH = Math.max(MIN_WIDGET_SIZE, drag.startH + dy);
      // The top-left in canvas-space is fixed here; we compute the offset
      // that keeps it pinned given the NEW size (since some anchors back
      // into top-left from a different corner of the widget).
      const fixedTl = { x: drag.startX, y: drag.startY };
      next[drag.index] = {
        ...w,
        size: { width: newW, height: newH },
        offset: offsetForTopLeft(fixedTl, { width: newW, height: newH }, w.anchor, canvas),
      };
    }
    onChange(next);
  };

  const onMouseUp = () => {
    if (drag) setDrag(null);
  };

  // ---- rendering helpers ----

  // 9-zone anchor cross-hairs faintly in the background.
  const anchorLines = useMemo(() => ({
    vCenter: canvas.width / 2,
    hMiddle: canvas.height / 2,
  }), [canvas]);

  const widgetRects = widgets.map((w, i) => {
    const tl = widgetTopLeft(w, canvas);
    const isSelected = i === selectedIndex;
    return { w, i, tl, isSelected };
  });

  return (
    <svg
      ref={svgRef}
      width={viewW}
      height={viewH}
      viewBox={`0 0 ${canvas.width} ${canvas.height}`}
      preserveAspectRatio="xMidYMid meet"
      onMouseMove={onMouseMove}
      onMouseUp={onMouseUp}
      onMouseLeave={onMouseUp}
      onClick={() => onSelect(-1)}
      style={{
        background: 'var(--color-bg-elev-1)',
        border: '1px solid var(--color-border)',
        borderRadius: 'var(--radius)',
        userSelect: 'none',
      }}
    >
      {/* Canvas extents */}
      <rect x={0} y={0} width={canvas.width} height={canvas.height}
            fill="var(--color-bg)" />
      {/* Anchor crosshairs */}
      <line x1={anchorLines.vCenter} y1={0}
            x2={anchorLines.vCenter} y2={canvas.height}
            stroke="var(--color-border)" strokeDasharray="8 8" strokeWidth={1} />
      <line x1={0} y1={anchorLines.hMiddle}
            x2={canvas.width} y2={anchorLines.hMiddle}
            stroke="var(--color-border)" strokeDasharray="8 8" strokeWidth={1} />

      {/* Widgets */}
      {widgetRects.map(({ w, i, tl, isSelected }) => (
        <g key={i}>
          <rect
            x={tl.x} y={tl.y} width={w.size.width} height={w.size.height}
            fill={kindColor(w.widgetKind)}
            opacity={isSelected ? 0.8 : 0.55}
            stroke={isSelected ? 'var(--color-accent)' : 'rgba(255,255,255,0.5)'}
            strokeWidth={isSelected ? 4 : 2}
            onMouseDown={(e) => onWidgetMouseDown(e, i)}
            onClick={(e) => { e.stopPropagation(); onSelect(i); }}
            style={{ cursor: disabled ? 'default' : 'move' }}
          >
            <title>{`${w.widgetKind} (anchor: ${w.anchor})`}</title>
          </rect>
          <text
            x={tl.x + w.size.width / 2}
            y={tl.y + w.size.height / 2}
            fontSize={Math.max(20, Math.min(w.size.width / 6, 48))}
            fill="rgba(0,0,0,0.85)"
            fontWeight={600}
            textAnchor="middle"
            dominantBaseline="middle"
            pointerEvents="none"
          >
            {w.widgetKind}
          </text>
          {isSelected && !disabled && (
            // Resize handle: bottom-right corner.
            <rect
              x={tl.x + w.size.width - HANDLE_SIZE * 2}
              y={tl.y + w.size.height - HANDLE_SIZE * 2}
              width={HANDLE_SIZE * 4}
              height={HANDLE_SIZE * 4}
              fill="var(--color-accent)"
              stroke="var(--color-bg)"
              strokeWidth={2}
              onMouseDown={(e) => onResizeMouseDown(e, i)}
              style={{ cursor: 'nwse-resize' }}
            >
              <title>Drag to resize</title>
            </rect>
          )}
        </g>
      ))}
    </svg>
  );
}

function clamp(v: number, lo: number, hi: number): number {
  return v < lo ? lo : (v > hi ? hi : v);
}

function kindColor(k: string): string {
  switch (k) {
    case 'Health':   return '#ff8a8a';
    case 'Resource': return '#8ad0ff';
    case 'Radar':    return '#a8d28a';
    case 'Minimap':  return '#a8d28a';
    case 'Chat':     return '#9aa1b6';
    case 'QuestLog': return '#ffc88a';
    case 'Hotbar':   return '#c79aff';
    case 'Custom':   return '#f5b73a';
    default:         return '#9aa1b6';
  }
}
