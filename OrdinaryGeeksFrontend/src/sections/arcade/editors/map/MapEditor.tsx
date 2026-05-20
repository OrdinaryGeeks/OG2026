import { useCallback, useMemo, useRef, useState } from 'react';
import type { EditorProps } from '../registry';

interface Tile {
  t: string;
  h?: number;
  blocked?: boolean;
}

interface POI {
  id: string;
  x: number;
  y: number;
  z?: number;
  icon?: string;
  label?: string;
  triggerEventName?: string;
  triggerRadius?: number;
  tags?: string[];
}

interface MapData {
  kind: 'world' | 'region' | 'dungeon';
  width: number;
  height: number;
  parentMapId?: string | null;
  tileSet?: string;
  tiles: Tile[];
  pois: POI[];
  ambient?: Record<string, unknown>;
}

const DEFAULT_PALETTE: Array<{ key: string; color: string; label: string }> = [
  { key: 'floor',      color: '#3a4051', label: 'Floor' },
  { key: 'wall',       color: '#1a1d24', label: 'Wall' },
  { key: 'water',      color: '#2d6a9c', label: 'Water' },
  { key: 'lava',       color: '#a13c20', label: 'Lava' },
  { key: 'void',       color: '#000000', label: 'Void' },
  { key: 'door',       color: '#a07336', label: 'Door' },
  { key: 'stairsUp',   color: '#7ed4a3', label: 'Stairs ↑' },
  { key: 'stairsDown', color: '#d47e7e', label: 'Stairs ↓' },
];

const CELL_PX = 18;
const POI_DOT = '#f5b73a';

function defaultMap(): MapData {
  const w = 16, h = 12;
  return {
    kind: 'region',
    width: w,
    height: h,
    tileSet: 'default',
    tiles: Array.from({ length: w * h }, () => ({ t: 'floor' })),
    pois: [],
  };
}

/**
 * Specialty editor for MapDefinition envelopes.
 *
 * Layout:
 *   Top row: kind, dimensions, tileset (resize re-fills with floor; warns on shrink).
 *   Left:   palette (click to select active brush; right-click to set "blocked" overlay).
 *   Center: canvas-based tile grid (drag to paint).
 *   Right:  POI list (add at last-clicked cell, edit fields, delete).
 */
export function MapEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  // Treat untyped value as MapData; backfill missing fields so the editor never NPEs
  // on a freshly-created envelope.
  const data: MapData = useMemo(() => {
    const v = (value as Partial<MapData> | null | undefined) ?? null;
    if (!v || !Array.isArray(v.tiles) || !v.width || !v.height) return defaultMap();
    return {
      kind: v.kind ?? 'region',
      width: v.width,
      height: v.height,
      parentMapId: v.parentMapId ?? null,
      tileSet: v.tileSet ?? 'default',
      tiles: v.tiles,
      pois: v.pois ?? [],
      ambient: v.ambient,
    };
  }, [value]);

  const [brush, setBrush] = useState<string>('floor');
  const [paintBlocked, setPaintBlocked] = useState<boolean | null>(null);
  const isPaintingRef = useRef(false);
  const [lastClicked, setLastClicked] = useState<{ x: number; y: number } | null>(null);

  const update = useCallback((next: MapData) => onChange(next as unknown), [onChange]);

  // --- dimension changes -------------------------------------------------

  const resize = (newW: number, newH: number) => {
    const w = Math.max(1, Math.min(1024, Math.floor(newW)));
    const h = Math.max(1, Math.min(1024, Math.floor(newH)));
    if (w === data.width && h === data.height) return;

    if ((w < data.width || h < data.height) && !confirm(`Shrinking from ${data.width}×${data.height} to ${w}×${h} will discard out-of-bounds tiles and POIs. Continue?`)) {
      return;
    }

    const nextTiles: Tile[] = [];
    for (let y = 0; y < h; y++) {
      for (let x = 0; x < w; x++) {
        const oldIdx = y * data.width + x;
        nextTiles.push(y < data.height && x < data.width ? data.tiles[oldIdx]! : { t: 'floor' });
      }
    }
    const nextPois = data.pois.filter((p) => p.x >= 0 && p.x < w && p.y >= 0 && p.y < h);
    update({ ...data, width: w, height: h, tiles: nextTiles, pois: nextPois });
  };

  // --- painting ----------------------------------------------------------

  const paintCell = (x: number, y: number) => {
    if (disabled) return;
    if (x < 0 || y < 0 || x >= data.width || y >= data.height) return;
    const idx = y * data.width + x;
    const cur = data.tiles[idx]!;
    const next: Tile = paintBlocked !== null
      ? { ...cur, blocked: paintBlocked }
      : { ...cur, t: brush };
    if (next.t === cur.t && next.blocked === cur.blocked && next.h === cur.h) return;
    const tiles = data.tiles.slice();
    tiles[idx] = next;
    update({ ...data, tiles });
  };

  // --- POI ---------------------------------------------------------------

  const addPoi = () => {
    const xy = lastClicked ?? { x: Math.floor(data.width / 2), y: Math.floor(data.height / 2) };
    const id = `poi-${Date.now().toString(36)}`;
    update({ ...data, pois: [...data.pois, { id, x: xy.x, y: xy.y }] });
  };

  const updatePoi = (idx: number, patch: Partial<POI>) => {
    const next = data.pois.slice();
    next[idx] = { ...next[idx]!, ...patch };
    update({ ...data, pois: next });
  };

  const removePoi = (idx: number) => {
    const next = data.pois.slice();
    next.splice(idx, 1);
    update({ ...data, pois: next });
  };

  const colorFor = (t: string) => DEFAULT_PALETTE.find((p) => p.key === t)?.color ?? '#5a4d75';

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '180px 1fr 280px', gap: 16, alignItems: 'start' }}>
      {/* Palette */}
      <div className="card col">
        <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>Brush</div>
        {DEFAULT_PALETTE.map((p) => (
          <button
            key={p.key}
            onClick={() => { setBrush(p.key); setPaintBlocked(null); }}
            disabled={disabled}
            style={{
              display: 'flex',
              alignItems: 'center',
              gap: 8,
              justifyContent: 'flex-start',
              borderColor: brush === p.key && paintBlocked === null ? 'var(--color-accent)' : undefined,
            }}
          >
            <span style={{ width: 14, height: 14, background: p.color, border: '1px solid #000', borderRadius: 2 }} />
            {p.label}
          </button>
        ))}

        <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em', marginTop: 12 }}>
          Overlay
        </div>
        <button
          onClick={() => setPaintBlocked(paintBlocked === true ? null : true)}
          disabled={disabled}
          style={{ borderColor: paintBlocked === true ? 'var(--color-accent)' : undefined }}
        >
          Set blocked
        </button>
        <button
          onClick={() => setPaintBlocked(paintBlocked === false ? null : false)}
          disabled={disabled}
          style={{ borderColor: paintBlocked === false ? 'var(--color-accent)' : undefined }}
        >
          Clear blocked
        </button>
      </div>

      {/* Canvas + dimension controls */}
      <div className="col">
        <div className="card row" style={{ flexWrap: 'wrap', gap: 12 }}>
          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Kind</span>
            <select
              value={data.kind}
              onChange={(e) => update({ ...data, kind: e.target.value as MapData['kind'] })}
              disabled={disabled}
            >
              <option value="world">world</option>
              <option value="region">region</option>
              <option value="dungeon">dungeon</option>
            </select>
          </label>
          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Width</span>
            <input
              type="number" min={1} max={1024}
              value={data.width}
              onChange={(e) => resize(Number(e.target.value), data.height)}
              disabled={disabled}
              style={{ width: 80 }}
            />
          </label>
          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Height</span>
            <input
              type="number" min={1} max={1024}
              value={data.height}
              onChange={(e) => resize(data.width, Number(e.target.value))}
              disabled={disabled}
              style={{ width: 80 }}
            />
          </label>
          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Tile set</span>
            <input
              value={data.tileSet ?? ''}
              onChange={(e) => update({ ...data, tileSet: e.target.value || 'default' })}
              disabled={disabled}
              style={{ width: 140 }}
            />
          </label>
          {data.kind === 'dungeon' && (
            <label className="col" style={{ gap: 2, fontSize: 12 }}>
              <span className="muted">Parent map id</span>
              <input
                value={data.parentMapId ?? ''}
                onChange={(e) => update({ ...data, parentMapId: e.target.value || null })}
                disabled={disabled}
                style={{ width: 180 }}
              />
            </label>
          )}
        </div>

        <div
          className="card"
          style={{
            padding: 8,
            overflow: 'auto',
            cursor: disabled ? 'not-allowed' : 'crosshair',
            // Don't let drag-paint trigger native drag/select.
            userSelect: 'none',
          }}
          onMouseLeave={() => { isPaintingRef.current = false; }}
          onMouseUp={() => { isPaintingRef.current = false; }}
        >
          <Grid
            data={data}
            colorFor={colorFor}
            cellPx={CELL_PX}
            onCellMouseDown={(x, y) => {
              isPaintingRef.current = true;
              setLastClicked({ x, y });
              paintCell(x, y);
            }}
            onCellMouseEnter={(x, y) => {
              if (isPaintingRef.current) paintCell(x, y);
            }}
          />
          <div className="muted" style={{ fontSize: 12, marginTop: 8 }}>
            Click to paint · drag to paint multiple · {lastClicked ? `last click: (${lastClicked.x}, ${lastClicked.y})` : 'click a cell to anchor POI placement'}
          </div>
        </div>
      </div>

      {/* POIs */}
      <div className="card col" style={{ gap: 8 }}>
        <div className="row">
          <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>POIs</div>
          <div className="spacer" />
          <button onClick={addPoi} disabled={disabled || data.pois.length >= 1024}>+ Add</button>
        </div>
        {data.pois.length === 0 && <div className="muted" style={{ fontSize: 12 }}>No POIs. Click a cell on the map, then press Add.</div>}
        {data.pois.map((p, i) => (
          <div key={`${p.id}:${i}`} className="card" style={{ background: 'var(--color-bg-elev-2)', padding: 8 }}>
            <div className="row">
              <input
                value={p.id}
                onChange={(e) => updatePoi(i, { id: e.target.value })}
                disabled={disabled}
                placeholder="id"
                style={{ flex: 1 }}
              />
              <button className="danger" onClick={() => removePoi(i)} disabled={disabled} aria-label={`Remove POI ${p.id}`}>×</button>
            </div>
            <div className="row" style={{ marginTop: 4 }}>
              <label className="col" style={{ gap: 2, fontSize: 11, flex: 1 }}>
                <span className="muted">x</span>
                <input
                  type="number" min={0} max={data.width - 1}
                  value={p.x}
                  onChange={(e) => updatePoi(i, { x: Number(e.target.value) })}
                  disabled={disabled}
                />
              </label>
              <label className="col" style={{ gap: 2, fontSize: 11, flex: 1 }}>
                <span className="muted">y</span>
                <input
                  type="number" min={0} max={data.height - 1}
                  value={p.y}
                  onChange={(e) => updatePoi(i, { y: Number(e.target.value) })}
                  disabled={disabled}
                />
              </label>
            </div>
            <input
              style={{ marginTop: 4, width: '100%' }}
              placeholder="label (optional)"
              value={p.label ?? ''}
              onChange={(e) => updatePoi(i, { label: e.target.value || undefined })}
              disabled={disabled}
            />
            <input
              style={{ marginTop: 4, width: '100%' }}
              placeholder="triggerEventName (optional)"
              value={p.triggerEventName ?? ''}
              onChange={(e) => updatePoi(i, { triggerEventName: e.target.value || undefined })}
              disabled={disabled}
            />
          </div>
        ))}
      </div>
    </div>
  );
}

interface GridProps {
  data: MapData;
  colorFor: (t: string) => string;
  cellPx: number;
  onCellMouseDown: (x: number, y: number) => void;
  onCellMouseEnter: (x: number, y: number) => void;
}

function Grid({ data, colorFor, cellPx, onCellMouseDown, onCellMouseEnter }: GridProps) {
  const w = data.width, h = data.height;
  const totalW = w * cellPx, totalH = h * cellPx;

  // For maps over ~64x64 we'd want canvas instead of DOM cells. Inline grid is
  // fine for typical hand-authored maps; the schema cap is 1024×1024.
  const cells = [];
  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const tile = data.tiles[y * w + x];
      if (!tile) continue;
      const isBlocked = tile.blocked === true;
      cells.push(
        <div
          key={`${x}:${y}`}
          onMouseDown={() => onCellMouseDown(x, y)}
          onMouseEnter={() => onCellMouseEnter(x, y)}
          style={{
            position: 'absolute',
            left: x * cellPx,
            top: y * cellPx,
            width: cellPx,
            height: cellPx,
            background: colorFor(tile.t),
            outline: '1px solid rgba(0,0,0,0.25)',
            ...(isBlocked && {
              backgroundImage:
                'repeating-linear-gradient(45deg, rgba(255,255,255,0.18) 0 2px, transparent 2px 6px)',
            }),
          }}
        />
      );
    }
  }

  return (
    <div style={{ position: 'relative', width: totalW, height: totalH }}>
      {cells}
      {/* POI dots overlay */}
      {data.pois.map((p, i) => (
        <div
          key={`${p.id}:${i}`}
          title={`${p.id}${p.label ? ` — ${p.label}` : ''}`}
          style={{
            position: 'absolute',
            left: p.x * cellPx + cellPx / 2 - 4,
            top: p.y * cellPx + cellPx / 2 - 4,
            width: 8,
            height: 8,
            borderRadius: 4,
            background: POI_DOT,
            boxShadow: '0 0 0 2px rgba(0,0,0,0.6)',
            pointerEvents: 'none',
          }}
        />
      ))}
    </div>
  );
}
