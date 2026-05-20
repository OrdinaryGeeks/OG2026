import { useCallback, useMemo, useRef, useState } from 'react';
import type { CurveKeyframe } from './types';

interface Props {
  keyframes: CurveKeyframe[];
  /** Domain right edge. Auto-grows if any keyframe exceeds it. */
  domainMax: number;
  /** Whether time snaps to integer on drag-end. */
  snapTimeToInteger: boolean;
  xAxisTitle: string;
  /** Stroke color for the curve. CSS var or hex. */
  color: string;
  onChange: (next: CurveKeyframe[]) => void;
  disabled?: boolean;
  width?: number;
  height?: number;
}

const MARGIN = { top: 12, right: 24, bottom: 32, left: 56 };
/** Pad above/below the keyframe value range so handles aren't clipped. */
const Y_PAD = 0.15;
/**
 * Anchor for the value axis when keyframes are flat — without this, a curve
 * stuck at value=1.0 everywhere would have zero domain and divide-by-zero in
 * the world↔svg transform. We always show at least [0, 2].
 */
const Y_FLOOR = 0;
const Y_CEIL_MIN = 2;

interface DragState {
  index: number;
}

/**
 * Multiplier curve editor for ScalingRubric. Mirror of LevelCurve's
 * CurveChart, but tuned for the differences:
 *   - Y axis is a multiplier (decimals, typically 0..3) — not integer XP.
 *   - X domain is per-curve (gameTime/playerLevel/zoneLevel use different scales).
 *   - Time snapping is conditional (gameTime is continuous; level axes snap).
 *   - A "1.0 baseline" reference line is always drawn so authors see when
 *     they're scaling above/below identity.
 *
 * Editing rules match LevelCurve:
 *   - Drag a circle to move it (snaps on release if snapTimeToInteger).
 *   - Click a line segment to insert a keyframe at that x.
 *   - Right-click a circle to delete (only when ≥ 3 keyframes; schema min is 2).
 */
export function ScalingCurveChart({
  keyframes,
  domainMax,
  snapTimeToInteger,
  xAxisTitle,
  color,
  onChange,
  disabled = false,
  width = 560,
  height = 280,
}: Props) {
  const svgRef = useRef<SVGSVGElement | null>(null);
  const [drag, setDrag] = useState<DragState | null>(null);

  const innerW = width - MARGIN.left - MARGIN.right;
  const innerH = height - MARGIN.top - MARGIN.bottom;

  // Auto-fit X domain so a too-distant keyframe is still visible. We never
  // shrink below domainMax — that's the authored "expected range" for the axis.
  const xMin = 0;
  const xMax = Math.max(
    domainMax,
    keyframes.reduce((m, k) => (k.time > m ? k.time : m), 0),
  );

  // Y domain: include all values, plus baseline 1.0, plus padding.
  const { yMin, yMax } = useMemo(() => {
    const vs = keyframes.map((k) => k.value);
    const lo = Math.min(Y_FLOOR, ...vs, 1);
    const hi = Math.max(Y_CEIL_MIN, ...vs, 1);
    const range = hi - lo;
    return {
      yMin: lo - range * Y_PAD,
      yMax: hi + range * Y_PAD,
    };
  }, [keyframes]);

  const worldToSvg = useCallback(
    (t: number, v: number): [number, number] => {
      const sx = MARGIN.left + ((t - xMin) / (xMax - xMin || 1)) * innerW;
      const sy =
        MARGIN.top +
        innerH -
        ((v - yMin) / (yMax - yMin || 1)) * innerH;
      return [sx, sy];
    },
    [xMin, xMax, yMin, yMax, innerW, innerH],
  );

  const svgToWorld = useCallback(
    (sx: number, sy: number): [number, number] => {
      const t = xMin + ((sx - MARGIN.left) / innerW) * (xMax - xMin);
      const v = yMin + ((MARGIN.top + innerH - sy) / innerH) * (yMax - yMin);
      return [t, v];
    },
    [xMin, xMax, yMin, yMax, innerW, innerH],
  );

  /** Sorted by time, with same-time entries deduped (keep first). */
  const frames = useMemo(() => {
    const sorted = [...keyframes].sort((a, b) => a.time - b.time);
    const out: CurveKeyframe[] = [];
    for (const k of sorted) {
      if (out.length === 0 || out[out.length - 1]!.time !== k.time) out.push(k);
    }
    return out;
  }, [keyframes]);

  const xTicks = useMemo(() => {
    // ~6 ticks. Use round numbers when domain is integer, else fractions.
    const stepRaw = (xMax - xMin) / 6;
    const stepRounded = niceStep(stepRaw);
    const ticks: number[] = [];
    for (let v = 0; v <= xMax + 1e-9; v += stepRounded) ticks.push(round1(v));
    return ticks;
  }, [xMin, xMax]);

  const yTicks = useMemo(() => {
    const stepRaw = (yMax - yMin) / 5;
    const step = niceStep(stepRaw);
    const ticks: number[] = [];
    const start = Math.ceil(yMin / step) * step;
    for (let v = start; v <= yMax + 1e-9; v += step) ticks.push(round2(v));
    return ticks;
  }, [yMin, yMax]);

  // ---- handlers ----
  const onCircleMouseDown = (e: React.MouseEvent, index: number) => {
    if (disabled) return;
    e.preventDefault();
    setDrag({ index });
  };

  const onSvgMouseMove = (e: React.MouseEvent<SVGSVGElement>) => {
    if (!drag || disabled) return;
    const svg = svgRef.current;
    if (!svg) return;
    const pt = svgPoint(svg, e.clientX, e.clientY);
    const [t, v] = svgToWorld(pt.x, pt.y);
    const next = [...keyframes];
    next[drag.index] = {
      ...next[drag.index]!,
      time: clamp(t, xMin, xMax),
      value: v, // Y is unconstrained — multipliers can be anything reasonable.
    };
    onChange(next);
  };

  const onSvgMouseUp = () => {
    if (!drag) return;
    if (snapTimeToInteger) {
      const next = [...keyframes];
      const k = next[drag.index]!;
      next[drag.index] = { ...k, time: Math.round(k.time) };
      onChange(next);
    }
    setDrag(null);
  };

  const onSvgMouseLeave = () => setDrag(null);

  const onSegmentClick = (e: React.MouseEvent<SVGLineElement>) => {
    if (disabled) return;
    const svg = svgRef.current;
    if (!svg) return;
    const pt = svgPoint(svg, e.clientX, e.clientY);
    const [tRaw, v] = svgToWorld(pt.x, pt.y);
    const t = snapTimeToInteger ? Math.round(tRaw) : round2(tRaw);
    onChange([...keyframes, { time: t, value: round2(v) }]);
  };

  const onCircleContextMenu = (e: React.MouseEvent, index: number) => {
    e.preventDefault();
    if (disabled) return;
    if (frames.length <= 2) return; // schema floor
    const target = frames[index];
    if (!target) return;
    const next = keyframes.filter(
      (k) =>
        !(
          k.time === target.time &&
          k.value === target.value &&
          (k.inTangent ?? 0) === (target.inTangent ?? 0) &&
          (k.outTangent ?? 0) === (target.outTangent ?? 0)
        ),
    );
    onChange(next);
  };

  // y position of the y=1.0 baseline line. Skipped if 1.0 is outside the
  // visible Y domain (e.g. an author shifted everything to 5.0+ for some reason).
  const baseline1 = useMemo(() => {
    if (1.0 < yMin || 1.0 > yMax) return null;
    const [, sy] = worldToSvg(0, 1.0);
    return sy;
  }, [yMin, yMax, worldToSvg]);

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
      <rect
        x={MARGIN.left}
        y={MARGIN.top}
        width={innerW}
        height={innerH}
        fill="var(--color-bg)"
      />

      {/* Y grid + labels */}
      {yTicks.map((v) => {
        const [, sy] = worldToSvg(0, v);
        return (
          <g key={`y-${v}`}>
            <line
              x1={MARGIN.left}
              y1={sy}
              x2={MARGIN.left + innerW}
              y2={sy}
              stroke="var(--color-border)"
              strokeDasharray="2 4"
            />
            <text
              x={MARGIN.left - 8}
              y={sy}
              textAnchor="end"
              dominantBaseline="middle"
              fontSize="11"
              fill="var(--color-text-muted)"
            >
              {formatMultiplier(v)}
            </text>
          </g>
        );
      })}

      {/* X grid + labels */}
      {xTicks.map((t) => {
        const [sx] = worldToSvg(t, 0);
        return (
          <g key={`x-${t}`}>
            <line
              x1={sx}
              y1={MARGIN.top}
              x2={sx}
              y2={MARGIN.top + innerH}
              stroke="var(--color-border)"
              strokeDasharray="2 4"
            />
            <text
              x={sx}
              y={MARGIN.top + innerH + 16}
              textAnchor="middle"
              fontSize="11"
              fill="var(--color-text-muted)"
            >
              {snapTimeToInteger ? Math.round(t).toString() : formatTime(t)}
            </text>
          </g>
        );
      })}

      {/* Axis titles */}
      <text
        x={MARGIN.left + innerW / 2}
        y={height - 6}
        textAnchor="middle"
        fontSize="11"
        fill="var(--color-text-muted)"
      >
        {xAxisTitle}
      </text>
      <text
        x={12}
        y={MARGIN.top + innerH / 2}
        textAnchor="middle"
        fontSize="11"
        fill="var(--color-text-muted)"
        transform={`rotate(-90 12 ${MARGIN.top + innerH / 2})`}
      >
        Multiplier
      </text>

      {/* y=1.0 baseline marker */}
      {baseline1 !== null && (
        <g>
          <line
            x1={MARGIN.left}
            y1={baseline1}
            x2={MARGIN.left + innerW}
            y2={baseline1}
            stroke="var(--color-text-muted)"
            strokeDasharray="6 4"
            strokeWidth={1}
            opacity={0.65}
          />
          <text
            x={MARGIN.left + innerW - 4}
            y={baseline1 - 4}
            textAnchor="end"
            fontSize="10"
            fill="var(--color-text-muted)"
            opacity={0.7}
          >
            1.0×
          </text>
        </g>
      )}

      {/* Line segments — click to insert. Rendered under handles. */}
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
              stroke={color}
              strokeWidth={2}
              style={{ cursor: disabled ? 'default' : 'copy' }}
              onClick={onSegmentClick}
            />
          );
        })}

      {/* Drag handles */}
      {keyframes.map((k, i) => {
        const [sx, sy] = worldToSvg(k.time, k.value);
        return (
          <circle
            key={`pt-${i}`}
            cx={sx}
            cy={sy}
            r={5}
            fill={color}
            stroke="var(--color-bg)"
            strokeWidth={1.5}
            style={{ cursor: disabled ? 'default' : 'grab' }}
            onMouseDown={(e) => onCircleMouseDown(e, i)}
            onContextMenu={(e) => onCircleContextMenu(e, i)}
          />
        );
      })}
    </svg>
  );
}

// ---------- utilities ----------

function svgPoint(svg: SVGSVGElement, clientX: number, clientY: number): { x: number; y: number } {
  const pt = svg.createSVGPoint();
  pt.x = clientX;
  pt.y = clientY;
  const ctm = svg.getScreenCTM();
  if (!ctm) return { x: 0, y: 0 };
  const inv = ctm.inverse();
  const local = pt.matrixTransform(inv);
  return { x: local.x, y: local.y };
}

function clamp(v: number, lo: number, hi: number) {
  return Math.max(lo, Math.min(hi, v));
}

function round1(v: number): number {
  return Math.round(v * 10) / 10;
}
function round2(v: number): number {
  return Math.round(v * 100) / 100;
}

/**
 * Round a step to a "nice" power-of-10 multiple (1, 2, 5, 10, 20, 50…).
 * Same idea as d3-scale's nice ticks; this avoids 0.317-spaced gridlines.
 */
function niceStep(raw: number): number {
  if (raw <= 0) return 1;
  const exp = Math.floor(Math.log10(raw));
  const base = Math.pow(10, exp);
  const ratio = raw / base;
  if (ratio < 1.5) return base;
  if (ratio < 3) return 2 * base;
  if (ratio < 7) return 5 * base;
  return 10 * base;
}

function formatMultiplier(v: number): string {
  // Show one decimal for sub-integer steps, two for very fine.
  const abs = Math.abs(v);
  if (abs >= 10) return v.toFixed(0) + '×';
  if (abs >= 1) return v.toFixed(1) + '×';
  return v.toFixed(2) + '×';
}

function formatTime(v: number): string {
  // Currently only used for the byGameTime axis where v is in seconds. If a
  // future axis is continuous-but-not-time, gate this behind a prop instead.
  if (v >= 60) {
    const m = Math.floor(v / 60);
    const s = Math.round(v - m * 60);
    return s === 0 ? `${m}m` : `${m}m${s}s`;
  }
  return `${Math.round(v)}s`;
}
