import { useEffect, useState } from 'react';

/**
 * Returns whole seconds elapsed since [startedAt]. Ticks once per second
 * while [active] is true. When [active] flips false the value freezes —
 * useful for showing the final elapsed when a session ends.
 *
 * Returns 0 when startedAt is null.
 */
export function useElapsedSeconds(startedAt: string | null, active: boolean): number {
  const [now, setNow] = useState<number>(() => Date.now());

  useEffect(() => {
    if (!active) return;
    // Align the next tick to the next wall-clock second so the visible
    // counter ticks in sync with real time.
    const msToNextSecond = 1000 - (Date.now() % 1000);
    const first = setTimeout(() => {
      setNow(Date.now());
      const interval = setInterval(() => setNow(Date.now()), 1000);
      cleanups.push(() => clearInterval(interval));
    }, msToNextSecond);
    const cleanups: Array<() => void> = [() => clearTimeout(first)];
    return () => { cleanups.forEach(fn => fn()); };
  }, [active]);

  if (!startedAt) return 0;
  const start = new Date(startedAt).getTime();
  if (Number.isNaN(start)) return 0;
  return Math.max(0, Math.floor((now - start) / 1000));
}
