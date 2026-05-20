import { useCallback, useMemo, useRef, useState } from 'react';
import type { Keyframe } from './types';

interface Props {
  keyframes: Keyframe[];
  maxLevel: number;
  /** Emitted when the user manipulates the curve. The full sorted, deduped array is provided. */
  onChange: (next: Keyframe[]) => void;
  disabled?: boolean;
  /** Total chart size in SVG units (also CSS px in the default rendering). */
  width?: number;
  height?: number;
}

interface DragState {
  index: number;
}

/** Plot-area margins in SVG units, excluding axis labels. */
const MARGIN = { top: 12, right: 24, bottom: 32, left: 56 };
/** Vertical headroom above the largest value so the topmost handle isn't clipped. */
const Y_HEADROOM = 1.1;

/**
 * Hand-rolled SVG line chart for editing a LevelCurve.
 *
 * Why hand-rolled: recharts isn't a dependency yet, and adding it for one
 * editor isn't justified. The interactions we need (drag handles, click to
 * insert) would require custom Dot renderers in recharts anyway, so the
 * code-size argument tilts toward writing it ourselves.
 *
 * Coordinate model:
 *   - World: x = level (1..maxLevel), y = XP value (0..maxValue * Y_HEADROOM).
 *   - SVG: standard top-left origin. We invert y in worldToSvg.
 *
 * Editing rules:
 *   - Drag a circle to move it. Snap time to nearest integer level on release.
 *   - Click on a line segment to insert a keyframe at that level.
 *   - Right-click a circle to delete it (only allowed if there are ≥ 3 frames;
 *     schema requires min 2).
 */
export function CurveChart({
  keyframes,
  maxLevel,
  onChange,
  disabled = false,
  width = 560,
  height = 320,
}: Props) {
  const svgRef = useRef<SVGSVGElement | null>(null);
  const [drag, setDrag] = useState<DragState | null>(null);
  /**
   * The keyframe array reflecting the in-progress drag — same shape as `keyframes`
   * but with the dragging keyframe at the cursor's current world position. We
   * commit (sort + emit) only when the drag releases.
   */
  const [draftFrames, setDraftFrames] = useState<Keyframe[] | null>(null);

  const frames = draftFrames ?? keyframes;

  const yScaleMax = useMemo(() => {
    const peak = frames.reduce((a, k) => Math.max(a, k.value), 1);
    return peak * Y_HEADROOM;
  }, [frames]);

  const innerW = width - MARGIN.left - MARGIN.right;
  const innerH = height - MARGIN.top - MARGIN.bottom;

  const worldToSvg = useCallback((x: number, y: number): [number, number] => {
    const sx = MARGIN.left + ((x - 1) / Math.max(1, maxLevel - 1)) * innerW;
    const sy = MARGIN.top + innerH - (y / yScaleMax) * innerH;
    return [sx, sy];
  }, [maxLevel, innerW, innerH, yScaleMax]);

  /**
   * Convert a screen-space point (clientX, clientY from a mouse event) into
   * world (level, value) coordinates. Uses the SVG's screen CTM so this works
   * correctly under CSS transforms and HiDPI.
   */
  const screenToWorld = useCallback((clientX: number, clientY: number): [number, number] | null => {
    const svg = svgRef.current;
    if (!svg) return null;
    const ctm = svg.getScreenCTM();
    if (!ctm) return null;
    const pt = svg.createSVGPoint();
    pt.x = clientX;
    pt.y = clientY;
    const local = pt.matrixTransform(ctm.inverse());
    // Reverse worldToSvg.
    const x = 1 + ((local.x - MARGIN.left) / innerW) * Math.max(1, maxLevel - 1);
    const y = ((MARGIN.top + innerH - local.y) / innerH) * yScaleMax;
    return [x, y];
  }, [innerW, innerH, yScaleMax, maxLevel]);

  // ---- Sort + commit helpers ----
  const sortAndDedup = (arr: Keyframe[]): Keyframe[] => {
    const sorted = [...arr].sort((a, b) => a.time - b.time);
    // If two keyframes share a level after snapping, keep the most recently
    // moved one (the dragged one wins). The way we use this, the dragged
    // entry is always already in the array — we just drop earlier duplicates.
    const seen = new Map<number, Keyframe>();
    for (const k of sorted) seen.set(k.time, k);
    return Array.from(seen.values()).sort((a, b) => a.time - b.time);
  };

  // ---- Mouse handlers on handles ----

  const onHandleMouseDown = (e: React.MouseEvent<SVGCircleElement>, index: number) => {
    if (disabled) return;
    e.preventDefault();
    e.stopPropagation();
    setDrag({ index });
    setDraftFrames(frames);
  };

  const onSvgMouseMove = (e: React.MouseEvent<SVGSVGElement>) => {
    if (!drag) return;
    const w = screenToWorld(e.clientX, e.clientY);
    if (!w) return;
    const [rawX, rawY] = w;
    // Clamp to plot bounds while dragging — preview stays inside the chart.
    const clampedX = Math.max(1, Math.min(maxLevel, rawX));
    const clampedY = Math.max(0, rawY);
    setDraftFrames((prev) => {
      if (!prev) return prev;
      const copy = prev.slice();
      const k = copy[drag.index]!;
      copy[drag.index] = { ...k, time: clampedX, value: clampedY };
      return copy;
    });
  };

  const onSvgMouseUp = () => {
    if (!drag || !draftFrames) {
      setDrag(null);
      return;
    }
    // Commit: snap time to nearest integer, sort, dedupe, emit.
    const k = draftFrames[drag.index]!;
    const snapped: Keyframe = {
      ...k,
      time: Math.round(k.time),
      value: Math.max(0, k.value),
    };
    const next = draftFrames.slice();
    next[drag.index] = snapped;
    onChange(sortAndDedup(next));
    setDrag(null);
    setDraftFrames(null);
  };

  const onSvgMouseLeave = () => {
    // Treat a leave as a release — otherwise the cursor can escape the SVG
    // mid-drag and we'd never finish.
    if (drag) onSvgMouseUp();
  };

  // ---- Click on segment to insert a keyframe ----
  const onSegmentClick = (e: React.MouseEvent<SVGLineElement>) => {
    if (disabled || drag) return;
    const w = screenToWorld(e.clientX, e.clientY);
    if (!w) return;
    const [rx, ry] = w;
    const time = Math.round(Math.max(1, Math.min(maxLevel, rx)));
    // Don't insert a duplicate level — if the level already exists, no-op.
    if (keyframes.some((k) => k.time === time)) return;
    const next: Keyframe[] = [...keyframes, { time, value: Math.max(0, ry) }];
    onChange(sortAndDedup(next));
  };

  // ---- Right-click handle to delete ----
  const onHandleContextMenu = (e: React.MouseEvent<SVGCircleElement>, index: number) => {
    e.preventDefault();
    if (disabled) return;
    if (keyframes.length <= 2) return; // schema requires ≥ 2
    const next = keyframes.filter((_, i) => i !== index);
    onChange(next);
  };

  // ---- Axis tick rendering ----

  const xTicks = useMemo(() => {
    // Up to 8 ticks across the level range, snapped to integers.
    const count = Math.min(8, maxLevel);
    const step = Math.max(1, Math.round(maxLevel / count));
    const result: number[] = [];
    for (let l = 1; l <= maxLevel; l += step) result.push(l);
    if (result[result.length - 1] !== maxLevel) result.push(maxLevel);
    return result;
  }, [maxLevel]);

  const yTicks = useMemo(() => {
    // 5 ticks: 0, 25%, 50%, 75%, 100% of yScaleMax, rounded.
    return [0, 0.25, 0.5, 0.75, 1].map((f) => Math.round(yScaleMax * f));
  }, [yScaleMax]);

  // ---- Render ----

  return (
    <svg
      ref={svgRef}
      width={width}
      height={height}
      viewBox={`0 0 ${width} ${height}`}
      onMouseMove={onSvgMouseMove}
      onMouseUp={onSvgMouseUp}
      onMouseLeave={onSvgMouseLeave}
      style={{
        background: 'var(--color-bg-elev-1)',
        border: '1px solid var(--color-border)',
        borderRadius: 'var(--radius)',
        userSelect: 'none',
      }}
    >
      {/* Plot-area background */}
      <rect
        x={MARGIN.left}
        y={MARGIN.top}
        width={innerW}
        height={innerH}
        fill="var(--color-bg)"
      />

      {/* Y-axis grid + labels */}
      {yTicks.map((v) => {
        const [, sy] = worldToSvg(1, v);
        return (
          <g key={`y-${v}`}>
            <line x1={MARGIN.left} y1={sy} x2={MARGIN.left + innerW} y2={sy}
                  stroke="var(--color-border)" strokeDasharray="2 4" />
            <text x={MARGIN.left - 8} y={sy} textAnchor="end" dominantBaseline="middle"
                  fontSize="11" fill="var(--color-text-muted)">
              {formatXp(v)}
            </text>
          </g>
        );
      })}

      {/* X-axis grid + labels */}
      {xTicks.map((l) => {
        const [sx] = worldToSvg(l, 0);
        return (
          <g key={`x-${l}`}>
            <line x1={sx} y1={MARGIN.top} x2={sx} y2={MARGIN.top + innerH}
                  stroke="var(--color-border)" strokeDasharray="2 4" />
            <text x={sx} y={MARGIN.top + innerH + 16} textAnchor="middle"
                  fontSize="11" fill="var(--color-text-muted)">
              {l}
            </text>
          </g>
        );
      })}

      {/* Axis titles */}
      <text x={MARGIN.left + innerW / 2} y={height - 6} textAnchor="middle"
            fontSize="11" fill="var(--color-text-muted)">
        Level
      </text>
      <text x={12} y={MARGIN.top + innerH / 2} textAnchor="middle"
            fontSize="11" fill="var(--color-text-muted)"
            transform={`rotate(-90 12 ${MARGIN.top + innerH / 2})`}>
        Cumulative XP
      </text>

      {/* Line segments — clickable to insert. We render them under the handles
          so the handles take pointer events first. */}
      {frames.length >= 2 &&
        frames.slice(0, -1).map((k, i) => {
          const next = frames[i + 1]!;
          const [x1, y1] = worldToSvg(k.time, k.value);
          const [x2, y2] = worldToSvg(next.time, next.value);
          return (
            <line
              key={`seg-${i}`}
              x1={x1}
              y1={y1}
              x2={x2}
              y2={y2}
              stroke="var(--color-accent)"
              strokeWidth={2}
              onClick={onSegmentClick}
              style={{
                cursor: disabled ? 'default' : 'copy',
                pointerEvents: 'visibleStroke',
              }}
            />
          );
        })}

      {/* Handles. Drawn last so they sit on top of segments. */}
      {frames.map((k, i) => {
        const [cx, cy] = worldToSvg(k.time, k.value);
        const isDragging = drag?.index === i;
        return (
          <circle
            key={`pt-${i}`}
            cx={cx}
            cy={cy}
            r={isDragging ? 7 : 5}
            fill={isDragging ? 'var(--color-warning)' : 'var(--color-accent)'}
            stroke="var(--color-bg)"
            strokeWidth={2}
            onMouseDown={(e) => onHandleMouseDown(e, i)}
            onContextMenu={(e) => onHandleContextMenu(e, i)}
            style={{
              cursor: disabled ? 'default' : 'grab',
            }}
          >
            <title>L{Math.round(k.time)} → {formatXp(k.value)} XP{keyframes.length > 2 ? ' (right-click to delete)' : ''}</title>
          </circle>
        );
      })}
    </svg>
  );
}

/** Compact XP formatter — 1234 → "1.2k", 1000000 → "1M". */
function formatXp(n: number): string {
  if (n < 1000) return String(Math.round(n));
  if (n < 1_000_000) return `${(n / 1000).toFixed(n < 10_000 ? 1 : 0)}k`;
  return `${(n / 1_000_000).toFixed(1)}M`;
}
