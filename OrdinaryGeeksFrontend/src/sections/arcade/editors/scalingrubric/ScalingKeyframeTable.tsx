import type { CurveKeyframe } from './types';

interface Props {
  keyframes: CurveKeyframe[];
  /** Whether time values must be integers. */
  snapTimeToInteger: boolean;
  /** Title for the time column header (e.g. "Game time (s)" or "Player level"). */
  timeColumnLabel: string;
  onChange: (next: CurveKeyframe[]) => void;
  disabled?: boolean;
}

/**
 * Text-input table for keyframe precision editing. The chart is great for
 * rough shaping but a designer who wants exactly value=2.5 at level=10
 * needs a text input. Mirrors LevelCurve's KeyframeTable pattern.
 */
export function ScalingKeyframeTable({
  keyframes,
  snapTimeToInteger,
  timeColumnLabel,
  onChange,
  disabled = false,
}: Props) {
  const update = (i: number, patch: Partial<CurveKeyframe>) => {
    const next = [...keyframes];
    next[i] = { ...next[i]!, ...patch };
    onChange(next);
  };

  const remove = (i: number) => {
    if (keyframes.length <= 2) return;     // schema floor: minItems 2
    onChange(keyframes.filter((_, idx) => idx !== i));
  };

  const append = () => {
    // New keyframe is appended at "next obvious time" — last+1 if integer
    // axis, last + 10% of domain if continuous. Value defaults to baseline 1.0
    // so the appended row is a no-op until the author moves it.
    const last = keyframes[keyframes.length - 1];
    if (!last) {
      onChange([{ time: 0, value: 1.0 }, { time: 1, value: 1.0 }]);
      return;
    }
    const step = snapTimeToInteger ? 1 : Math.max(1, Math.round(last.time * 0.1));
    onChange([...keyframes, { time: last.time + step, value: 1.0 }]);
  };

  return (
    <table style={{ width: '100%', fontSize: 13 }}>
      <thead>
        <tr>
          <th style={{ textAlign: 'left' }}>{timeColumnLabel}</th>
          <th style={{ textAlign: 'left' }}>Multiplier</th>
          <th style={{ textAlign: 'left' }}>In tangent</th>
          <th style={{ textAlign: 'left' }}>Out tangent</th>
          <th style={{ width: 1 }}></th>
        </tr>
      </thead>
      <tbody>
        {keyframes.map((k, i) => (
          <tr key={i}>
            <td>
              <input
                type="number"
                step={snapTimeToInteger ? 1 : 0.1}
                value={k.time}
                disabled={disabled}
                onChange={(e) => {
                  const raw = Number.parseFloat(e.target.value);
                  if (Number.isNaN(raw)) return;
                  const t = snapTimeToInteger ? Math.round(raw) : raw;
                  update(i, { time: t });
                }}
                style={{ width: '100%' }}
              />
            </td>
            <td>
              <input
                type="number"
                step="0.05"
                value={k.value}
                disabled={disabled}
                onChange={(e) => {
                  const v = Number.parseFloat(e.target.value);
                  if (Number.isNaN(v)) return;
                  update(i, { value: v });
                }}
                style={{ width: '100%' }}
              />
            </td>
            <td>
              <input
                type="number"
                step="0.1"
                value={k.inTangent ?? 0}
                disabled={disabled}
                onChange={(e) => {
                  const v = Number.parseFloat(e.target.value);
                  if (Number.isNaN(v)) return;
                  update(i, { inTangent: v });
                }}
                style={{ width: '100%' }}
              />
            </td>
            <td>
              <input
                type="number"
                step="0.1"
                value={k.outTangent ?? 0}
                disabled={disabled}
                onChange={(e) => {
                  const v = Number.parseFloat(e.target.value);
                  if (Number.isNaN(v)) return;
                  update(i, { outTangent: v });
                }}
                style={{ width: '100%' }}
              />
            </td>
            <td>
              <button
                type="button"
                disabled={disabled || keyframes.length <= 2}
                title={keyframes.length <= 2 ? 'Schema requires at least 2 keyframes' : 'Remove'}
                aria-label={`Remove keyframe ${i + 1}`}
                onClick={() => remove(i)}
              >
                ×
              </button>
            </td>
          </tr>
        ))}
      </tbody>
      <tfoot>
        <tr>
          <td colSpan={5} style={{ paddingTop: 6 }}>
            <button type="button" onClick={append} disabled={disabled}>
              + Add keyframe
            </button>
          </td>
        </tr>
      </tfoot>
    </table>
  );
}
