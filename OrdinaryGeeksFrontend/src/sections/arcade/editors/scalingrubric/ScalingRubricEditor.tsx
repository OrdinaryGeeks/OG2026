import { useMemo, useState } from 'react';
import type { EditorProps } from '../registry';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import { ScalingCurveChart } from './ScalingCurveChart';
import { ScalingKeyframeTable } from './ScalingKeyframeTable';
import {
  AXIS_METADATA,
  defaultRubricData,
  type AppliesTo,
  type CombineMode,
  type CurveAxisKey,
  type CurveKeyframe,
  type ScalingCurve,
  type ScalingRubricData,
  type WrapMode,
} from './types';

const COMBINE_MODES: ReadonlyArray<{ key: CombineMode; label: string; help: string }> = [
  {
    key: 'multiply',
    label: 'Multiply',
    help:
      "Final = byGameTime × byPlayerLevel × byZoneLevel. Standard for compounding scaling effects.",
  },
  { key: 'add', label: 'Add', help: "Final = byGameTime + byPlayerLevel + byZoneLevel - 2 (sum of multipliers minus identity offsets)." },
  { key: 'max', label: 'Max', help: "Final = max(byGameTime, byPlayerLevel, byZoneLevel). Floors scaling at the strongest axis only." },
];

const APPLIES_TO_FIELDS: ReadonlyArray<{ key: keyof AppliesTo; label: string }> = [
  { key: 'enemyHp', label: 'Enemy HP' },
  { key: 'enemyDamage', label: 'Enemy damage' },
  { key: 'lootDropRate', label: 'Loot drop rate' },
  { key: 'lootTier', label: 'Loot tier' },
];

const WRAP_MODES: ReadonlyArray<{ key: WrapMode; label: string }> = [
  { key: 'clamp', label: 'Clamp (hold endpoints)' },
  { key: 'loop', label: 'Loop (wrap around)' },
  { key: 'pingpong', label: 'Ping-pong (reverse)' },
];

/**
 * Specialty editor for the ScalingRubric kind: three multiplier curves
 * (gameTime, playerLevel, zoneLevel), a combine mode, and an "applies to"
 * field set.
 *
 * Layout:
 *   - Header row: combine mode dropdown + appliesTo checkboxes.
 *   - Tab strip selecting one of the three curves.
 *   - Chart for the active curve (drag handles, click-to-insert, right-click-to-delete).
 *   - Keyframe table beneath the chart for precise edits.
 *   - Wrap-mode controls beneath the table.
 *
 * The author can switch between curves freely without losing the others —
 * each curve's keyframes live in their own slot of the data object.
 */
export function ScalingRubricEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  // Lazy default for new envelopes — the schema requires three curves, so an
  // empty `value` here means the user just clicked "new" and we need to
  // populate sensible defaults.
  const data: ScalingRubricData = useMemo(() => coerce(value), [value]);

  const [activeCurve, setActiveCurve] = useState<CurveAxisKey>('byGameTime');
  const fieldId = useFieldIds();

  const update = (next: ScalingRubricData) => onChange(next);

  const curve = data[activeCurve];
  const meta = AXIS_METADATA[activeCurve];

  const updateCurve = (next: ScalingCurve) => update({ ...data, [activeCurve]: next });
  const updateKeyframes = (next: CurveKeyframe[]) => updateCurve({ ...curve, keyframes: next });

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ----- Combine mode + appliesTo header ----- */}
      <div className="card">
        <div className="row" style={{ alignItems: 'flex-start', gap: 24, flexWrap: 'wrap' }}>
          <div className="col" style={{ gap: 6, minWidth: 240 }}>
            <label htmlFor={fieldId('combineMode')} style={{ fontSize: 12, color: 'var(--color-text-muted)' }}>Combine mode</label>
            <select
              id={fieldId('combineMode')}
              value={data.combineMode ?? 'multiply'}
              disabled={disabled}
              onChange={(e) => update({ ...data, combineMode: e.target.value as CombineMode })}
            >
              {COMBINE_MODES.map((m) => (
                <option key={m.key} value={m.key}>
                  {m.label}
                </option>
              ))}
            </select>
            <span className="muted" style={{ fontSize: 11 }}>
              {COMBINE_MODES.find((m) => m.key === (data.combineMode ?? 'multiply'))?.help}
            </span>
          </div>

          <div className="col" style={{ gap: 6, minWidth: 240, flex: 1 }}>
            <label style={{ fontSize: 12, color: 'var(--color-text-muted)' }}>Applies to</label>
            <div className="row" style={{ flexWrap: 'wrap', gap: 12 }}>
              {APPLIES_TO_FIELDS.map((f) => (
                <label
                  key={f.key}
                  className="row"
                  style={{ gap: 4, fontSize: 13, alignItems: 'center' }}
                >
                  <input
                    type="checkbox"
                    checked={data.appliesTo?.[f.key] ?? false}
                    disabled={disabled}
                    onChange={(e) =>
                      update({
                        ...data,
                        appliesTo: {
                          ...data.appliesTo,
                          [f.key]: e.target.checked,
                        },
                      })
                    }
                  />
                  {f.label}
                </label>
              ))}
            </div>
            <span className="muted" style={{ fontSize: 11 }}>
              Fields the multiplier output gets multiplied into at runtime.
            </span>
          </div>
        </div>
      </div>

      {/* ----- Curve selector tabs ----- */}
      <div className="row" style={{ gap: 4 }}>
        {(Object.keys(AXIS_METADATA) as CurveAxisKey[]).map((k) => {
          const m = AXIS_METADATA[k];
          const isActive = activeCurve === k;
          return (
            <button
              key={k}
              type="button"
              onClick={() => setActiveCurve(k)}
              style={{
                padding: '6px 12px',
                fontSize: 13,
                background: isActive ? 'var(--color-bg-elev-2)' : 'transparent',
                color: isActive ? 'var(--color-text)' : 'var(--color-text-muted)',
                borderColor: isActive ? m.color : 'var(--color-border)',
                borderStyle: 'solid',
                borderWidth: 1,
                borderRadius: 'var(--radius)',
                cursor: 'pointer',
              }}
            >
              <span
                aria-hidden
                style={{
                  display: 'inline-block',
                  width: 10,
                  height: 10,
                  background: m.color,
                  borderRadius: 2,
                  marginRight: 6,
                  verticalAlign: 'middle',
                }}
              />
              {m.label}
              <span className="muted" style={{ marginLeft: 6, fontSize: 11 }}>
                {data[k].keyframes.length} pts
              </span>
            </button>
          );
        })}
      </div>

      {/* ----- Active curve ----- */}
      <div className="col" style={{ gap: 12 }}>
        <span className="muted" style={{ fontSize: 12 }}>{meta.description}</span>
        <ScalingCurveChart
          keyframes={curve.keyframes}
          domainMax={meta.defaultMaxTime}
          snapTimeToInteger={meta.snapTimeToInteger}
          xAxisTitle={meta.xAxisTitle}
          color={meta.color}
          onChange={updateKeyframes}
          disabled={disabled}
        />
        <span className="muted" style={{ fontSize: 11 }}>
          Drag handles to reshape. Click a segment to insert. Right-click a handle to delete (min 2).
        </span>
      </div>

      {/* ----- Keyframe table ----- */}
      <div className="card" style={{ padding: 12 }}>
        <ScalingKeyframeTable
          keyframes={curve.keyframes}
          snapTimeToInteger={meta.snapTimeToInteger}
          timeColumnLabel={meta.xAxisTitle}
          onChange={updateKeyframes}
          disabled={disabled}
        />
      </div>

      {/* ----- Wrap modes ----- */}
      <div className="card">
        <div className="row" style={{ gap: 24, alignItems: 'flex-start' }}>
          <div className="col" style={{ gap: 4 }}>
            <label style={{ fontSize: 12, color: 'var(--color-text-muted)' }}>Pre-wrap</label>
            <select
              value={curve.preWrap ?? 'clamp'}
              disabled={disabled}
              onChange={(e) => updateCurve({ ...curve, preWrap: e.target.value as WrapMode })}
            >
              {WRAP_MODES.map((w) => (
                <option key={w.key} value={w.key}>{w.label}</option>
              ))}
            </select>
          </div>
          <div className="col" style={{ gap: 4 }}>
            <label style={{ fontSize: 12, color: 'var(--color-text-muted)' }}>Post-wrap</label>
            <select
              value={curve.postWrap ?? 'clamp'}
              disabled={disabled}
              onChange={(e) => updateCurve({ ...curve, postWrap: e.target.value as WrapMode })}
            >
              {WRAP_MODES.map((w) => (
                <option key={w.key} value={w.key}>{w.label}</option>
              ))}
            </select>
          </div>
          <span className="muted" style={{ fontSize: 11, alignSelf: 'flex-end' }}>
            Behavior outside the keyframe range. "Clamp" holds the endpoint values; "loop"
            and "ping-pong" repeat the curve.
          </span>
        </div>
      </div>
    </div>
  );
}

/**
 * Coerce arbitrary input (could be {} on a brand-new envelope, or partially
 * populated, or fully populated round-tripped data) into a valid
 * ScalingRubricData with all three curves present.
 *
 * Defensive: schema validation runs at save time, but during editing we
 * could be passed any shape. This guards the chart renderer from crashing
 * on missing fields.
 */
function coerce(input: unknown): ScalingRubricData {
  const def = defaultRubricData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<ScalingRubricData>;
  return {
    combineMode: v.combineMode ?? def.combineMode,
    byGameTime: coerceCurve(v.byGameTime, def.byGameTime),
    byPlayerLevel: coerceCurve(v.byPlayerLevel, def.byPlayerLevel),
    byZoneLevel: coerceCurve(v.byZoneLevel, def.byZoneLevel),
    appliesTo: { ...def.appliesTo, ...v.appliesTo },
  };
}

function coerceCurve(input: unknown, fallback: ScalingCurve): ScalingCurve {
  if (typeof input !== 'object' || input === null) return fallback;
  const v = input as Partial<ScalingCurve>;
  const kf = Array.isArray(v.keyframes) ? v.keyframes : fallback.keyframes;
  // Normalize each keyframe to { time, value, inTangent?, outTangent? }.
  const cleaned: CurveKeyframe[] = kf
    .filter((k): k is CurveKeyframe =>
      typeof k === 'object' && k !== null &&
      typeof (k as CurveKeyframe).time === 'number' &&
      typeof (k as CurveKeyframe).value === 'number')
    .map((k) => ({
      time: k.time,
      value: k.value,
      inTangent: k.inTangent,
      outTangent: k.outTangent,
    }));
  // Schema floor — if cleaning left fewer than 2 keyframes, restore fallback.
  return {
    keyframes: cleaned.length >= 2 ? cleaned : fallback.keyframes,
    preWrap: v.preWrap ?? fallback.preWrap,
    postWrap: v.postWrap ?? fallback.postWrap,
  };
}
