import type { Keyframe } from './types';

interface Props {
  keyframes: Keyframe[];
  maxLevel: number;
  onChange: (next: Keyframe[]) => void;
  disabled?: boolean;
}

/**
 * Keyboard-accessible counterpart to the chart. Same data, two views:
 * the chart is the visual edit surface; this table is the precise/numeric one.
 *
 * Edits are committed on `onChange` of the input, which means each keystroke
 * pushes a re-render up — fine at this scale (a curve of 10 keyframes is large).
 */
export function KeyframeTable({ keyframes, maxLevel, onChange, disabled = false }: Props) {
  const setField = (index: number, field: 'time' | 'value', raw: string) => {
    const num = Number(raw);
    if (!Number.isFinite(num)) return;
    const next = keyframes.slice();
    const prev = next[index]!;
    if (field === 'time') {
      // Don't sort here — sorting on every keystroke makes the input lose focus
      // when the level changes order. Sort happens on Add Row / chart commits.
      next[index] = { ...prev, time: Math.max(1, Math.min(maxLevel, Math.round(num))) };
    } else {
      next[index] = { ...prev, value: Math.max(0, num) };
    }
    onChange(next);
  };

  const remove = (index: number) => {
    if (keyframes.length <= 2) return; // schema min
    onChange(keyframes.filter((_, i) => i !== index));
  };

  const addRow = () => {
    // Insert at the next available level. If maxLevel is full of keyframes
    // (every level used), add one duplicating the last and let the user
    // edit it.
    const used = new Set(keyframes.map((k) => k.time));
    let nextLevel = 1;
    for (let l = 1; l <= maxLevel; l++) {
      if (!used.has(l)) { nextLevel = l; break; }
      nextLevel = l;
    }
    const last = keyframes[keyframes.length - 1]!;
    const inserted: Keyframe = { time: nextLevel, value: last.value };
    const next = [...keyframes, inserted].sort((a, b) => a.time - b.time);
    onChange(next);
  };

  return (
    <div className="col" style={{ gap: 8 }}>
      <table style={{ borderCollapse: 'collapse', fontSize: 13 }}>
        <thead>
          <tr style={{ textAlign: 'left', color: 'var(--color-text-muted)' }}>
            <th style={{ padding: '4px 8px', fontWeight: 500 }}>Level</th>
            <th style={{ padding: '4px 8px', fontWeight: 500 }}>Cum. XP</th>
            <th style={{ padding: '4px 8px', fontWeight: 500 }}>XP for level</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {keyframes.map((k, i) => {
            const prevValue = i > 0 ? keyframes[i - 1]!.value : 0;
            const xpForLevel = Math.max(0, k.value - prevValue);
            return (
              <tr key={i}>
                <td style={{ padding: '2px 8px' }}>
                  <input
                    type="number"
                    value={k.time}
                    min={1}
                    max={maxLevel}
                    step={1}
                    onChange={(e) => setField(i, 'time', e.target.value)}
                    disabled={disabled}
                    style={{ width: 64 }}
                  />
                </td>
                <td style={{ padding: '2px 8px' }}>
                  <input
                    type="number"
                    value={k.value}
                    min={0}
                    step={1}
                    onChange={(e) => setField(i, 'value', e.target.value)}
                    disabled={disabled}
                    style={{ width: 96 }}
                  />
                </td>
                <td style={{ padding: '2px 8px', color: 'var(--color-text-muted)' }}>
                  {xpForLevel.toLocaleString()}
                </td>
                <td style={{ padding: '2px 8px' }}>
                  <button
                    type="button"
                    onClick={() => remove(i)}
                    disabled={disabled || keyframes.length <= 2}
                    title={keyframes.length <= 2 ? 'A curve needs at least 2 keyframes' : 'Delete keyframe'}
                    aria-label={`Delete keyframe ${i + 1}`}
                    style={{ padding: '2px 8px' }}
                  >
                    ×
                  </button>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
      <div className="row">
        <button type="button" onClick={addRow} disabled={disabled}>
          Add keyframe
        </button>
        <span className="muted" style={{ fontSize: 12 }}>
          {keyframes.length} keyframes
        </span>
      </div>
    </div>
  );
}
