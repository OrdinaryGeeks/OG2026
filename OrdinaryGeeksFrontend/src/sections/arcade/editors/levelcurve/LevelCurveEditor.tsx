import { useMemo } from 'react';
import type { EditorProps } from '../registry';
import type { LevelCurveData, Keyframe } from './types';
import { MAX_LEVEL_LIMIT, KEYFRAMES_MIN } from './types';
import { CurveChart } from './CurveChart';
import { KeyframeTable } from './KeyframeTable';

/**
 * Specialty editor for LevelCurve envelopes.
 *
 * Layout:
 *   - maxLevel input at the top.
 *   - Two-column body: chart on the left, keyframe table on the right.
 *   - Curve summary below — derived per-level XP costs at common breakpoints.
 *
 * The chart and table edit the same `keyframes` array. The chart pushes
 * sorted+deduped arrays on every commit; the table allows mid-edit states
 * (e.g. levels temporarily out of order while typing) and only sorts when
 * a row is added.
 *
 * Tangents (inTangent / outTangent) are not edited here. If they exist on
 * inbound data they're preserved on round-trip; the editor just treats
 * segments as linear visually.
 */
export function LevelCurveEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  // Coerce + normalize incoming data. Always emit a valid shape on first render.
  const data: LevelCurveData = useMemo(() => {
    const v = value as Partial<LevelCurveData> | null | undefined;
    const maxLevel = clampMaxLevel(v?.maxLevel);
    const rawFrames = Array.isArray(v?.keyframes) ? (v!.keyframes as Keyframe[]) : [];
    const frames = ensureMinFrames(rawFrames, maxLevel);
    return { maxLevel, keyframes: frames };
  }, [value]);

  // The schema requires keyframes >= 2; if the inbound data has only 1 we'd
  // have already padded above. The editor ALWAYS hands the parent a valid
  // value via these update helpers — never an array < 2 long.

  const updateMaxLevel = (raw: string) => {
    const n = clampMaxLevel(Number(raw));
    // If maxLevel shrinks, clamp any keyframes whose time is beyond it. We
    // never DELETE keyframes here — that's destructive — we just snap them.
    // Duplicates that result are deduped by sortAndDedup at commit time.
    const nextFrames: Keyframe[] = data.keyframes.map((k) =>
      k.time > n ? { ...k, time: n } : k
    );
    // Dedup to satisfy schema (each level appears at most once in practice).
    const dedup = dedupByTime(nextFrames);
    const ensured = ensureMinFrames(dedup, n);
    onChange({ maxLevel: n, keyframes: ensured } satisfies LevelCurveData);
  };

  const updateKeyframes = (next: Keyframe[]) => {
    const ensured = ensureMinFrames(next, data.maxLevel);
    onChange({ ...data, keyframes: ensured } satisfies LevelCurveData);
  };

  // Per-level summary: pick a few interesting levels to display.
  const summary = useMemo(() => buildSummary(data), [data]);

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <div className="row" style={{ alignItems: 'baseline', gap: 12 }}>
          <label className="row" style={{ gap: 6, alignItems: 'baseline' }}>
            <span className="muted" style={{ fontSize: 12 }}>Max level</span>
            <input
              type="number"
              min={1}
              max={MAX_LEVEL_LIMIT}
              step={1}
              value={data.maxLevel}
              disabled={disabled}
              onChange={(e) => updateMaxLevel(e.target.value)}
              style={{ width: 80 }}
            />
          </label>
          <span className="muted" style={{ fontSize: 12 }}>
            Edit the curve by dragging handles or the table on the right.
            Click a line segment to insert a keyframe; right-click a handle to delete.
          </span>
        </div>
      </div>

      <div className="row" style={{ alignItems: 'flex-start', gap: 16, flexWrap: 'wrap' }}>
        <CurveChart
          keyframes={data.keyframes}
          maxLevel={data.maxLevel}
          onChange={updateKeyframes}
          disabled={disabled}
        />
        <div className="card" style={{ background: 'var(--color-bg-elev-2)', minWidth: 320 }}>
          <KeyframeTable
            keyframes={data.keyframes}
            maxLevel={data.maxLevel}
            onChange={updateKeyframes}
            disabled={disabled}
          />
        </div>
      </div>

      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <strong style={{ fontSize: 13 }}>Curve at a glance</strong>
        <div className="row" style={{ gap: 24, marginTop: 8, flexWrap: 'wrap' }}>
          {summary.map((s) => (
            <div key={s.level} className="col" style={{ gap: 2, minWidth: 70 }}>
              <span className="muted" style={{ fontSize: 11 }}>L{s.level}</span>
              <span style={{ fontSize: 13 }}>{s.cumulative.toLocaleString()} XP</span>
              <span className="muted" style={{ fontSize: 11 }}>
                +{s.delta.toLocaleString()} from L{s.level - 1}
              </span>
            </div>
          ))}
        </div>
        <div className="muted" style={{ fontSize: 11, marginTop: 8 }}>
          Values between authored keyframes are linearly interpolated.
        </div>
      </div>
    </div>
  );
}

// -----------------------------------------------------------------------
// Pure helpers — kept at the bottom so the component reads top-down.
// -----------------------------------------------------------------------

function clampMaxLevel(n: number | undefined | null): number {
  const v = Number(n);
  if (!Number.isFinite(v)) return 50;
  return Math.max(1, Math.min(MAX_LEVEL_LIMIT, Math.round(v)));
}

function dedupByTime(frames: Keyframe[]): Keyframe[] {
  const seen = new Map<number, Keyframe>();
  for (const k of frames) seen.set(k.time, k);
  return Array.from(seen.values()).sort((a, b) => a.time - b.time);
}

/**
 * Pad to the schema minimum if needed. New synthetic frames are placed at the
 * extremes so the resulting curve is the most boring valid one (a flat line
 * from L1 to maxLevel). This prevents a fresh envelope from being broken on
 * first save.
 */
function ensureMinFrames(frames: Keyframe[], maxLevel: number): Keyframe[] {
  let next = dedupByTime(frames.filter((k) => Number.isFinite(k.time) && Number.isFinite(k.value)));
  if (next.length === 0) {
    next = [{ time: 1, value: 0 }, { time: maxLevel, value: 100 }];
  } else if (next.length < KEYFRAMES_MIN) {
    const last = next[next.length - 1]!;
    if (last.time < maxLevel) next.push({ time: maxLevel, value: Math.max(last.value, 100) });
    else next.push({ time: 1, value: 0 });
    next = dedupByTime(next);
  }
  return next;
}

interface SummaryRow { level: number; cumulative: number; delta: number }

/**
 * Pick informative levels to display: L2, L5, L10, L25, L50, L75, maxLevel,
 * filtered to those <= maxLevel and unique.
 */
function buildSummary(data: LevelCurveData): SummaryRow[] {
  const candidates = [2, 5, 10, 25, 50, 75, data.maxLevel];
  const levels = Array.from(new Set(candidates))
    .filter((l) => l >= 2 && l <= data.maxLevel)
    .sort((a, b) => a - b);

  const xpAt = (level: number): number => interpolate(data.keyframes, level);
  return levels.map((level) => {
    const cum = Math.round(xpAt(level));
    const prev = Math.round(xpAt(level - 1));
    return { level, cumulative: cum, delta: Math.max(0, cum - prev) };
  });
}

/**
 * Linear interpolation across the keyframe array. Frames are assumed sorted
 * by time. For level outside the authored range we clamp to the endpoint
 * value (no extrapolation — that's a pit of bad surprises).
 */
function interpolate(frames: Keyframe[], level: number): number {
  if (frames.length === 0) return 0;
  if (level <= frames[0]!.time) return frames[0]!.value;
  if (level >= frames[frames.length - 1]!.time) return frames[frames.length - 1]!.value;
  for (let i = 0; i < frames.length - 1; i++) {
    const a = frames[i]!;
    const b = frames[i + 1]!;
    if (level >= a.time && level <= b.time) {
      const span = b.time - a.time;
      if (span <= 0) return a.value;
      const t = (level - a.time) / span;
      return a.value + (b.value - a.value) * t;
    }
  }
  return 0;
}
