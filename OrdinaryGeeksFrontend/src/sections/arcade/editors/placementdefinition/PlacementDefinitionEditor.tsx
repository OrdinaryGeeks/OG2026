import { useMemo, useState } from 'react';
import type { EditorProps } from '../registry';
import { FieldRow } from '@arcade/components/forms/FieldRow';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import { EnvelopePicker } from '@arcade/components/refpicker/EnvelopePicker';
import { PlacementCanvas } from './PlacementCanvas';
import { useBuildingFootprints } from './useBuildingFootprints';
import { useMapDimensions } from './useMapDimensions';
import {
  defaultPlacement,
  defaultPlacementData,
  type Placement,
  type PlacementDefinitionData,
} from './types';

type ViewMode = 'visual' | 'table';

/**
 * Specialty editor for PlacementDefinition.
 *
 * <p>Two views over the same data:</p>
 * <ul>
 *   <li><strong>Visual</strong> — top-down SVG canvas showing the map's
 *       extent (from MapDefinition.width × height, treated as meters), with
 *       each placement drawn as a footprint rectangle (sized from the
 *       referenced BuildingDefinition's footprint, scaled, rotated). Drag a
 *       marker to move it; click empty space to add a placement at that
 *       coordinate; click a marker to select. Selected placement's full
 *       editing controls live in a side panel.</li>
 *   <li><strong>Table</strong> — original tabular layout. Useful for bulk
 *       editing, copy-paste, or jumping to a placement by index.</li>
 * </ul>
 *
 * <p>Both views write to the same data; the toggle is purely visual. Visual
 * mode falls back to a stub message when the map isn't yet picked or its
 * dimensions can't load.</p>
 *
 * <p><strong>Coordinate convention.</strong> Unity-style: X right, Y up, Z
 * forward. Top-down view shows the X/Z plane; placement.y is elevation,
 * editable in the side panel but not visible on the canvas.</p>
 */
export function PlacementDefinitionEditor({ value, onChange, disabled, gameSlug }: EditorProps<unknown>) {
  const data: PlacementDefinitionData = useMemo(() => coerce(value), [value]);
  const [view, setView] = useState<ViewMode>('visual');
  const [selectedIndex, setSelectedIndex] = useState<number>(-1);

  const update = (patch: Partial<PlacementDefinitionData>) => onChange({ ...data, ...patch });

  const placements = data.placements;
  const updatePlacements = (next: Placement[]) => update({ placements: next });
  const setPlacement = (i: number, patch: Partial<Placement>) => {
    const next = [...placements];
    next[i] = { ...next[i]!, ...patch };
    updatePlacements(next);
  };

  const removePlacement = (i: number) => {
    updatePlacements(placements.filter((_, idx) => idx !== i));
    if (selectedIndex === i) setSelectedIndex(-1);
    else if (selectedIndex > i) setSelectedIndex(selectedIndex - 1);
  };

  const addPlacementAt = (x: number, z: number) => {
    const next = [...placements, { ...defaultPlacement(), x, z }];
    updatePlacements(next);
    setSelectedIndex(next.length - 1);
  };

  // Hooks called unconditionally; queries gated on `enabled`.
  const mapDims = useMapDimensions(gameSlug, data.mapId);
  const buildingIds = useMemo(() => placements.map((p) => p.buildingId), [placements]);
  const footprints = useBuildingFootprints(gameSlug, buildingIds);

  return (
    <div className="col" style={{ gap: 16 }}>
      <MapCard
        data={data}
        gameSlug={gameSlug}
        disabled={disabled}
        onChange={(mapId) => update({ mapId })}
      />

      <div className="row" style={{ gap: 4, alignItems: 'center' }}>
        <button
          type="button"
          onClick={() => setView('visual')}
          style={tabStyle(view === 'visual')}
        >
          Visual
        </button>
        <button
          type="button"
          onClick={() => setView('table')}
          style={tabStyle(view === 'table')}
        >
          Table
        </button>
        <span className="spacer" style={{ flex: 1 }} />
        <span className="muted" style={{ fontSize: 12 }}>
          {placements.length} {placements.length === 1 ? 'placement' : 'placements'}
        </span>
      </div>

      {view === 'visual' ? (
        <VisualMode
          data={data}
          mapDims={mapDims}
          footprints={footprints}
          selectedIndex={selectedIndex}
          onSelect={setSelectedIndex}
          setPlacement={setPlacement}
          removePlacement={removePlacement}
          addPlacementAt={addPlacementAt}
          gameSlug={gameSlug}
          disabled={disabled}
        />
      ) : (
        <TableMode
          placements={placements}
          gameSlug={gameSlug}
          disabled={disabled}
          setPlacement={setPlacement}
          removePlacement={removePlacement}
          onAdd={() => updatePlacements([...placements, defaultPlacement()])}
        />
      )}
    </div>
  );
}

// ---- Map card -------------------------------------------------------------

interface MapCardProps {
  data: PlacementDefinitionData;
  gameSlug?: string;
  disabled?: boolean;
  onChange: (mapId: string) => void;
}

function MapCard({ data, gameSlug, disabled, onChange }: MapCardProps) {
  const fieldId = useFieldIds();
  return (
    <div className="card col" style={{ gap: 12 }}>
      <h3 style={{ margin: 0, fontSize: 14 }}>Map</h3>
      <FieldRow htmlFor={fieldId('mapId')} label="Map" required>
        <div className="col" style={{ gap: 4 }}>
          {gameSlug ? (
            <EnvelopePicker
              inputId={fieldId('mapId')}
              gameSlug={gameSlug}
              kind="MapDefinition"
              value={data.mapId || null}
              disabled={disabled}
              onChange={(next) => onChange(next ?? '')}
              placeholder="-- pick a map --"
            />
          ) : (
            <input
              id={fieldId('mapId')}
              type="text"
              value={data.mapId}
              disabled={disabled}
              onChange={(e) => onChange(e.target.value)}
              style={{ width: '100%' }}
            />
          )}
          <span className="muted" style={{ fontSize: 11 }}>
            The MapDefinition this set of placements applies to. WorldBuilder
            loads placements when the map's scene loads.
          </span>
        </div>
      </FieldRow>
    </div>
  );
}

// ---- Visual mode ----------------------------------------------------------

interface VisualModeProps {
  data: PlacementDefinitionData;
  mapDims: ReturnType<typeof useMapDimensions>;
  footprints: ReturnType<typeof useBuildingFootprints>;
  selectedIndex: number;
  onSelect: (i: number) => void;
  setPlacement: (i: number, patch: Partial<Placement>) => void;
  removePlacement: (i: number) => void;
  addPlacementAt: (x: number, z: number) => void;
  gameSlug?: string;
  disabled?: boolean;
}

function VisualMode({
  data, mapDims, footprints,
  selectedIndex, onSelect, setPlacement, removePlacement, addPlacementAt,
  gameSlug, disabled,
}: VisualModeProps) {
  if (!data.mapId) {
    return (
      <div className="card">
        <span className="muted">Pick a map above to see the visual placement editor.</span>
      </div>
    );
  }
  if (mapDims.loading) {
    return <div className="card"><span className="muted">Loading map dimensions…</span></div>;
  }
  if (mapDims.hasError || !mapDims.dims) {
    return (
      <div className="card">
        <span className="muted">
          Couldn't load the referenced map's dimensions. The map envelope may
          have been deleted, or you may not have access. The Table view still
          works.
        </span>
      </div>
    );
  }

  const selected = selectedIndex >= 0 ? data.placements[selectedIndex] : undefined;

  return (
    <div className="row" style={{ gap: 16, alignItems: 'flex-start', flexWrap: 'wrap' }}>
      <div className="col" style={{ gap: 6, flex: '1 1 720px', minWidth: 0 }}>
        <PlacementCanvas
          mapWidth={mapDims.dims.width}
          mapHeight={mapDims.dims.height}
          placements={data.placements}
          footprintsById={footprints.byId}
          selectedIndex={selectedIndex}
          onSelect={onSelect}
          onChange={setPlacement}
          onClickEmpty={addPlacementAt}
          disabled={disabled}
        />
        <span className="muted" style={{ fontSize: 11 }}>
          Map: <strong>{data.mapId}</strong> ({mapDims.dims.width}×{mapDims.dims.height}, kind=<code>{mapDims.dims.kind}</code>).
          Coordinates are in world units (1 tile = 1 m by convention).
          Click empty space to add. Drag markers to move. Buildings drawn with
          a dashed yellow outline don't have their footprint loaded
          (the BuildingDefinition envelope may be missing) — they fall back to
          a 2×2 m placeholder.
          {footprints.loading && <> Loading footprints…</>}
        </span>
      </div>

      <div className="col" style={{ gap: 12, flex: '0 1 320px', minWidth: 280 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>
          {selected ? `Placement #${selectedIndex + 1}` : 'No selection'}
        </h3>
        {selected ? (
          <PlacementRow
            placement={selected}
            onChange={(patch) => setPlacement(selectedIndex, patch)}
            onRemove={() => removePlacement(selectedIndex)}
            gameSlug={gameSlug}
            disabled={disabled}
            compact
          />
        ) : (
          <span className="muted" style={{ fontSize: 12 }}>
            Click a marker on the canvas, or click an empty area to add one.
          </span>
        )}
      </div>
    </div>
  );
}

// ---- Table mode -----------------------------------------------------------

interface TableModeProps {
  placements: Placement[];
  gameSlug?: string;
  disabled?: boolean;
  setPlacement: (i: number, patch: Partial<Placement>) => void;
  removePlacement: (i: number) => void;
  onAdd: () => void;
}

function TableMode({
  placements, gameSlug, disabled, setPlacement, removePlacement, onAdd,
}: TableModeProps) {
  return (
    <div className="card col" style={{ gap: 12 }}>
      <span className="muted" style={{ fontSize: 11 }}>
        Each row positions one BuildingDefinition in the map's local space.
      </span>
      {placements.map((p, i) => (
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
            <strong style={{ fontFamily: 'var(--font-mono)', fontSize: 12 }}>#{i + 1}</strong>
            <span className="spacer" style={{ flex: 1 }} />
            <button type="button" disabled={disabled} onClick={() => removePlacement(i)} aria-label={`Remove placement ${i + 1}`}>×</button>
          </div>
          <PlacementRow
            placement={p}
            onChange={(patch) => setPlacement(i, patch)}
            onRemove={() => removePlacement(i)}
            gameSlug={gameSlug}
            disabled={disabled}
          />
        </div>
      ))}
      <button type="button" disabled={disabled} onClick={onAdd} style={{ alignSelf: 'flex-start' }}>
        + Add placement
      </button>
    </div>
  );
}

// ---- Shared placement row -------------------------------------------------

interface PlacementRowProps {
  placement: Placement;
  onChange: (patch: Partial<Placement>) => void;
  onRemove: () => void;
  gameSlug?: string;
  disabled?: boolean;
  /** Compact layout for the side panel (50%-width fields, stacked rows). */
  compact?: boolean;
}

function PlacementRow({ placement, onChange, gameSlug, disabled, compact }: PlacementRowProps) {
  const p = placement;
  const fieldFlex = compact ? '0 0 calc(50% - 6px)' : '0 0 90px';
  const fieldId = useFieldIds();
  return (
    <div className="col" style={{ gap: 8 }}>
      <FieldRow htmlFor={fieldId('buildingId')} label="Building" required>
        {gameSlug ? (
          <EnvelopePicker
            inputId={fieldId('buildingId')}
            gameSlug={gameSlug}
            kind="BuildingDefinition"
            value={p.buildingId || null}
            disabled={disabled}
            onChange={(next) => onChange({ buildingId: next ?? '' })}
            placeholder="-- pick a building --"
          />
        ) : (
          <input
            id={fieldId('buildingId')}
            type="text"
            value={p.buildingId}
            disabled={disabled}
            onChange={(e) => onChange({ buildingId: e.target.value })}
            style={{ width: '100%' }}
          />
        )}
      </FieldRow>

      <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
        <FieldRow htmlFor={fieldId('x')} label="x" style={{ flex: fieldFlex }}>
          <input
            id={fieldId('x')}
            type="number" step={0.5}
            value={p.x}
            disabled={disabled}
            onChange={(e) => onChange({ x: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
        <FieldRow htmlFor={fieldId('y')} label="y" style={{ flex: fieldFlex }}>
          <input
            id={fieldId('y')}
            type="number" step={0.5}
            value={p.y}
            disabled={disabled}
            onChange={(e) => onChange({ y: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
        <FieldRow htmlFor={fieldId('z')} label="z" style={{ flex: fieldFlex }}>
          <input
            id={fieldId('z')}
            type="number" step={0.5}
            value={p.z}
            disabled={disabled}
            onChange={(e) => onChange({ z: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
        <FieldRow htmlFor={fieldId('rotationDeg')} label="Rotation (°)" style={{ flex: fieldFlex }}>
          <input
            id={fieldId('rotationDeg')}
            type="number" step={5}
            value={p.rotationDeg ?? 0}
            disabled={disabled}
            onChange={(e) => onChange({ rotationDeg: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
        <FieldRow htmlFor={fieldId('scale')} label="Scale" style={{ flex: fieldFlex }}>
          <input
            id={fieldId('scale')}
            type="number" step={0.1} min={0}
            value={p.scale ?? 1}
            disabled={disabled}
            onChange={(e) => onChange({ scale: numOr(e.target.value, 1) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
      </div>

      <FieldRow label="Tags">
        <PlacementTagsInput
          tags={p.tags ?? []}
          disabled={disabled}
          onChange={(next) => onChange({ tags: next })}
        />
      </FieldRow>
    </div>
  );
}

function PlacementTagsInput({
  tags, disabled, onChange,
}: { tags: string[]; disabled?: boolean; onChange: (next: string[]) => void }) {
  return (
    <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
      {tags.map((t, i) => (
        <span
          key={i}
          style={{
            padding: '2px 8px',
            background: 'var(--color-bg-elev-2)',
            border: '1px solid var(--color-border)',
            borderRadius: 'var(--radius)',
            fontSize: 12,
          }}
        >
          {t}
          <button type="button" disabled={disabled} onClick={() => onChange(tags.filter((_, idx) => idx !== i))}
                  style={{ marginLeft: 6, fontSize: 11 }} aria-label={`Remove tag ${t}`}>×</button>
        </span>
      ))}
      <input
        type="text"
        placeholder="tag + Enter"
        disabled={disabled}
        onKeyDown={(e) => {
          if (e.key !== 'Enter') return;
          e.preventDefault();
          const t = (e.currentTarget.value || '').trim();
          if (!t || tags.includes(t)) return;
          onChange([...tags, t]);
          e.currentTarget.value = '';
        }}
        style={{ flex: '1 1 160px' }}
      />
    </div>
  );
}


function numOr(raw: string, fallback: number): number {
  const v = Number.parseFloat(raw);
  return Number.isFinite(v) ? v : fallback;
}

function tabStyle(active: boolean): React.CSSProperties {
  return {
    padding: '6px 14px',
    fontSize: 13,
    background: active ? 'var(--color-bg-elev-2)' : 'transparent',
    color: active ? 'var(--color-text)' : 'var(--color-text-muted)',
    borderColor: active ? 'var(--color-accent)' : 'var(--color-border)',
    borderStyle: 'solid',
    borderWidth: 1,
    borderRadius: 'var(--radius)',
    cursor: 'pointer',
  };
}

// ---- coercion ----

function coerce(input: unknown): PlacementDefinitionData {
  const def = defaultPlacementData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<PlacementDefinitionData>;

  const placements: Placement[] = Array.isArray(v.placements)
    ? v.placements
        .filter((p): p is Placement =>
          typeof p === 'object' && p !== null
          && typeof (p as Placement).buildingId === 'string'
          && typeof (p as Placement).x === 'number'
          && typeof (p as Placement).y === 'number'
          && typeof (p as Placement).z === 'number')
        .map((p) => ({
          buildingId: p.buildingId,
          x: p.x, y: p.y, z: p.z,
          rotationDeg: typeof p.rotationDeg === 'number' ? p.rotationDeg : undefined,
          scale: typeof p.scale === 'number' ? p.scale : undefined,
          tags: Array.isArray(p.tags) ? p.tags.filter((t): t is string => typeof t === 'string') : undefined,
        }))
    : [];

  return {
    mapId: typeof v.mapId === 'string' ? v.mapId : '',
    placements,
  };
}
