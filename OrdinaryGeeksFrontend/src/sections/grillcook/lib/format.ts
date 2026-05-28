import type { CookingMethod, KnowledgeEntry } from '../types/models';
import { METHOD_LABELS } from '../types/models';

/** "165°F" */
export function fmtTemp(f: number | null | undefined): string {
  return f == null ? '—' : `${f}°F`;
}

/** "12 min" / "1 h 15 min" / "2 h" */
export function fmtMinutes(m: number | null | undefined): string {
  if (m == null) return '—';
  if (m < 60) return `${m} min`;
  const h = Math.floor(m / 60);
  const rem = m % 60;
  return rem > 0 ? `${h} h ${rem} min` : `${h} h`;
}

/** Convert seconds → "mm:ss" / "h:mm:ss". Used by the live timer in Stage 2b. */
export function fmtClock(seconds: number): string {
  const total = Math.max(0, Math.floor(seconds));
  const s = total % 60;
  const m = Math.floor(total / 60) % 60;
  const h = Math.floor(total / 3600);
  const pad = (n: number) => n.toString().padStart(2, '0');
  return h > 0 ? `${h}:${pad(m)}:${pad(s)}` : `${m}:${pad(s)}`;
}

export function methodLabel(m: CookingMethod): string { return METHOD_LABELS[m]; }

/** "Chicken — Breast, boneless" / "Chicken" if no cut */
export function entryTitle(e: { food: string; cut: string | null }): string {
  return e.cut ? `${e.food} — ${e.cut}` : e.food;
}

/** A short scannable summary for a knowledge card. */
export function entrySummary(e: KnowledgeEntry): string {
  const parts: string[] = [];
  if (e.tempF != null) parts.push(`${e.tempF}°F`);
  if (e.timeMinutes != null) {
    const u = e.timeUnit ? ` ${e.timeUnit}` : '';
    parts.push(`${fmtMinutes(e.timeMinutes)}${u}`);
  }
  if (e.internalTargetF != null) parts.push(`to ${e.internalTargetF}°F internal`);
  return parts.join(' · ');
}
