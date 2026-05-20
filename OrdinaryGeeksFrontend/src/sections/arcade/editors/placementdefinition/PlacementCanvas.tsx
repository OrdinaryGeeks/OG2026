import { useCallback, useMemo, useRef, useState } from 'react';
import type { Placement } from './types';
import type { BuildingFootprint } from './useBuildingFootprints';

interface Props {
  /** Map dimensions in tile/meter units. Map's X extent is `width`, Z extent is `height`. */
  mapWidth: number;
  mapHeight: number;
  placements: Placement[];
  /** Per-buildingId footprint; missing entries fall back to defaultFootprint. */
  footprintsById: Record<string, BuildingFootprint>;
  /** Index of the currently selected placement (-1 = none). */
  selectedIndex: number;
  onSelect: (index: number) => void;
  /** Patch a placement at index. */
  onChange: (index: number, patch: Partial<Placement>) => void;
  /** Empty-canvas click → add a placement at the world-space coordinate. */
  onClickEmpty: (worldX: number, worldZ: number) => void;
  disabled?: boolean;
  /** Pixel size of the SVG viewport. Inner world rect is letter-boxed inside. */
  width?: number;
  height?: number;
}

/**
 * Coordinate convention.
 *
 * <p>Unity convention: X right, Y up, Z forward. In a top-down view we
 * project onto the X/Z plane and treat MapDefinition's <code>width</code>
 * as the X extent and <code>height</code> as the Z extent. Placement
 * <code>x</code> is horizontal-screen, <code>z</code> is vertical-screen,
 * <code>y</code> is out-of-plane elevation (not visible here — edited in
 * the side panel).</p>
 *
 * <p>Aspect ratio: the map's world rect is letter-boxed inside the SVG
 * viewport so a 100×50 map and a 50×100 map both fit without distortion.
 * The world→screen scale is uniform on both axes.</p>
 */
const PADDING = 24;            // SVG-space padding around the world rect
const FALLBACK_FOOTPRINT: BuildingFootprint = { width: 2, depth: 2 };
const SELECTED_STROKE_WIDTH = 2.5;
const UNSELECTED_STROKE_WIDTH = 1;

interface DragState {
  index: number;
  // The marker's centre offset from the cursor at drag-start, in world space.
  // Without this, dragging would snap the marker centre to the cursor on the
  // first frame (jarring).
  worldOffsetX: number;
  worldOffsetZ: number;
}

export function PlacementCanvas({
  mapWidth, mapHeight, placements, footprintsById,
  selectedIndex, onSelect, onChange, onClickEmpty,
  disabled = false,
  width = 720, height = 480,
}: Props) {
  const svgRef = useRef<SVGSVGElement | null>(null);
  const [drag, setDrag] = useState<DragState | null>(null);

  // Inner world rect (in SVG-space pixels), letter-boxed.
  const inner = useMemo(() => {
    const availW = width - PADDING * 2;
    const availH = height - PADDING * 2;
    const scale = Math.min(availW / mapWidth, availH / mapHeight);
    const innerW = mapWidth * scale;
    const innerH = mapHeight * scale;
    const x0 = PADDING + (availW - innerW) / 2;
    const z0 = PADDING + (availH - innerH) / 2;
    return { x0, z0, innerW, innerH, scale };
  }, [width, height, mapWidth, mapHeight]);

  /** World (x_world, z_world) → SVG (x_screen, y_screen). */
  const worldToSvg = useCallback((wx: number, wz: number): [number, number] => {
    return [inner.x0 + wx * inner.scale, inner.z0 + wz * inner.scale];
  }, [inner]);

  /** Inverse of worldToSvg. */
  const svgToWorld = useCallback((sx: number, sy: number): [number, number] => {
    return [(sx - inner.x0) / inner.scale, (sy - inner.z0) / inner.scale];
  }, [inner]);

  /** Convert a DOM event's client coords to local SVG coords. */
  const eventToSvg = useCallback((e: { clientX: number; clientY: number }): { x: number; y: number } => {
    const svg = svgRef.current;
    if (!svg) return { x: 0, y: 0 };
    const pt = svg.createSVGPoint();
    pt.x = e.clientX; pt.y = e.clientY;
    const ctm = svg.getScreenCTM();
    if (!ctm) return { x: 0, y: 0 };
    const local = pt.matrixTransform(ctm.inverse());
    return { x: local.x, y: local.y };
  }, []);

  // Tile gridlines: every 5 units, capped at ~20 lines per axis to avoid clutter.
  const gridStep = useMemo(() => {
    const target = Math.max(mapWidth, mapHeight) / 20;
    // Round up to nearest 1, 2, 5, 10, 20, 50…
    if (target <= 1) return 1;
    if (target <= 2) return 2;
    if (target <= 5) return 5;
    const exp = Math.floor(Math.log10(target));
    const base = Math.pow(10, exp);
    const ratio = target / base;
    if (ratio < 1.5) return base;
    if (ratio < 3) return 2 * base;
    if (ratio < 7) return 5 * base;
    return 10 * base;
  }, [mapWidth, mapHeight]);

  const xGridlines = useMemo(() => {
    const out: number[] = [];
    for (let v = 0; v <= mapWidth + 0.01; v += gridStep) out.push(v);
    return out;
  }, [mapWidth, gridStep]);
  const zGridlines = useMemo(() => {
    const out: number[] = [];
    for (let v = 0; v <= mapHeight + 0.01; v += gridStep) out.push(v);
    return out;
  }, [mapHeight, gridStep]);

  // ---- handlers ----

  const onMarkerMouseDown = (e: React.MouseEvent, i: number) => {
    if (disabled) return;
    e.stopPropagation();
    onSelect(i);
    const p = placements[i]!;
    const { x, y } = eventToSvg(e);
    const [wx, wz] = svgToWorld(x, y);
    setDrag({ index: i, worldOffsetX: p.x - wx, worldOffsetZ: p.z - wz });
  };

  const onSvgMouseMove = (e: React.MouseEvent<SVGSVGElement>) => {
    if (!drag || disabled) return;
    const { x, y } = eventToSvg(e);
    const [wx, wz] = svgToWorld(x, y);
    const newX = clamp(wx + drag.worldOffsetX, 0, mapWidth);
    const newZ = clamp(wz + drag.worldOffsetZ, 0, mapHeight);
    onChange(drag.index, { x: round2(newX), z: round2(newZ) });
  };

  const onSvgMouseUp = () => setDrag(null);

  const onSvgMouseLeave = () => setDrag(null);

  const onSvgClick = (e: React.MouseEvent<SVGSVGElement>) => {
    if (disabled) return;
    if (drag) return;
    // Only treat clicks directly on the SVG background (not bubbled from a
    // marker) as "empty area" clicks.
    if (e.target !== e.currentTarget) return;
    const { x, y } = eventToSvg(e);
    const [wx, wz] = svgToWorld(x, y);
    if (wx < 0 || wx > mapWidth || wz < 0 || wz > mapHeight) return;
    onClickEmpty(round2(wx), round2(wz));
  };

  return (
    <svg
      ref={svgRef}
      width={width}
      height={height}
      viewBox={`0 0 ${width} ${height}`}
      onMouseMove={onSvgMouseMove}
      onMouseUp={onSvgMouseUp}
      onMouseLeave={onSvgMouseLeave}
      onClick={onSvgClick}
      style={{
        background: 'var(--color-bg-elev-1)',
        border: '1px solid var(--color-border)',
        borderRadius: 'var(--radius)',
        userSelect: 'none',
      }}
    >
      {/* World rect background — clickable as empty area. */}
      <rect
        x={inner.x0}
        y={inner.z0}
        width={inner.innerW}
        height={inner.innerH}
        fill="var(--color-bg)"
        stroke="var(--color-border)"
        strokeWidth={1}
      />

      {/* X gridlines */}
      {xGridlines.map((v) => {
        const [sx] = worldToSvg(v, 0);
        return (
          <g key={`x-${v}`}>
            <line
              x1={sx} x2={sx}
              y1={inner.z0} y2={inner.z0 + inner.innerH}
              stroke="var(--color-border)"
              strokeDasharray="2 4"
              strokeWidth={1}
              pointerEvents="none"
            />
            <text
              x={sx} y={inner.z0 + inner.innerH + 14}
              textAnchor="middle"
              fontSize={10}
              fill="var(--color-text-muted)"
              pointerEvents="none"
            >{v}</text>
          </g>
        );
      })}
      {/* Z gridlines */}
      {zGridlines.map((v) => {
        const [, sy] = worldToSvg(0, v);
        return (
          <g key={`z-${v}`}>
            <line
              x1={inner.x0} x2={inner.x0 + inner.innerW}
              y1={sy} y2={sy}
              stroke="var(--color-border)"
              strokeDasharray="2 4"
              strokeWidth={1}
              pointerEvents="none"
            />
            <text
              x={inner.x0 - 6} y={sy + 3}
              textAnchor="end"
              fontSize={10}
              fill="var(--color-text-muted)"
              pointerEvents="none"
            >{v}</text>
          </g>
        );
      })}

      {/* Axis legends */}
      <text
        x={inner.x0 + inner.innerW / 2}
        y={inner.z0 + inner.innerH + 30}
        textAnchor="middle"
        fontSize={11}
        fill="var(--color-text-muted)"
        pointerEvents="none"
      >
        X (world)
      </text>
      <text
        x={10}
        y={inner.z0 + inner.innerH / 2}
        textAnchor="middle"
        fontSize={11}
        fill="var(--color-text-muted)"
        transform={`rotate(-90 10 ${inner.z0 + inner.innerH / 2})`}
        pointerEvents="none"
      >
        Z (world)
      </text>

      {/* Placement markers */}
      {placements.map((p, i) => {
        const fp = footprintsById[p.buildingId] ?? FALLBACK_FOOTPRINT;
        const isSelected = i === selectedIndex;
        const isUnknown = !footprintsById[p.buildingId];
        const scale = p.scale ?? 1;
        const [sx, sy] = worldToSvg(p.x, p.z);
        const wPx = fp.width * scale * inner.scale;
        const dPx = fp.depth * scale * inner.scale;
        const rotation = p.rotationDeg ?? 0;
        return (
          <g
            key={i}
            transform={`translate(${sx} ${sy}) rotate(${rotation})`}
            style={{ cursor: disabled ? 'default' : 'grab' }}
            onMouseDown={(e) => onMarkerMouseDown(e, i)}
            onClick={(e) => { e.stopPropagation(); onSelect(i); }}
          >
            {/* Footprint rectangle. Stroke = selection emphasis; fill alpha
                fades for unselected to keep selection legible. */}
            <rect
              x={-wPx / 2}
              y={-dPx / 2}
              width={wPx}
              height={dPx}
              fill={isSelected ? 'var(--color-accent)' : isUnknown ? 'transparent' : 'var(--color-bg-elev-2)'}
              fillOpacity={isSelected ? 0.4 : 0.7}
              stroke={isSelected ? 'var(--color-accent)' : isUnknown ? 'var(--color-warning)' : 'var(--color-text-muted)'}
              strokeWidth={isSelected ? SELECTED_STROKE_WIDTH : UNSELECTED_STROKE_WIDTH}
              strokeDasharray={isUnknown ? '4 4' : undefined}
            />
            {/* Forward indicator (small line from centre toward +Z direction
                pre-rotation, so after rotation it shows the building's facing). */}
            <line
              x1={0} y1={0}
              x2={0} y2={dPx / 2}
              stroke={isSelected ? 'var(--color-accent)' : 'var(--color-text-muted)'}
              strokeWidth={1.5}
            />
            {/* Centre dot */}
            <circle r={2.5} fill={isSelected ? 'var(--color-accent)' : 'var(--color-text-muted)'} />
            {/* Index label, anti-rotated so it's always upright. */}
            <text
              x={0}
              y={-dPx / 2 - 4}
              textAnchor="middle"
              fontSize={10}
              fill="var(--color-text-muted)"
              pointerEvents="none"
              transform={`rotate(${-rotation})`}
            >
              #{i + 1}
            </text>
          </g>
        );
      })}

      {/* Hint when there's nothing placed yet. */}
      {placements.length === 0 && (
        <text
          x={inner.x0 + inner.innerW / 2}
          y={inner.z0 + inner.innerH / 2}
          textAnchor="middle"
          fontSize={12}
          fill="var(--color-text-muted)"
          pointerEvents="none"
        >
          Click anywhere to add a placement
        </text>
      )}
    </svg>
  );
}

function clamp(v: number, lo: number, hi: number) {
  return Math.max(lo, Math.min(hi, v));
}

function round2(v: number): number {
  return Math.round(v * 100) / 100;
}
