import { useEffect, useRef } from 'react';

/**
 * Runs [effect] after [deps] have been stable for [delayMs]. Cancels and
 * restarts the timer on every dep change. Cleans up on unmount.
 *
 * Used by the Cook page to batch live-edits of target/actual values into
 * a single PATCH after the user stops typing — important on slow mobile
 * connections at the grill.
 *
 * Note: the effect intentionally runs only after a real change, not on
 * mount. That avoids an unnecessary PATCH right after loading a session.
 */
export function useDebouncedEffect(
  effect: () => void | Promise<void>,
  deps: React.DependencyList,
  delayMs: number,
): void {
  const mounted = useRef(false);
  // Latest effect reference so we never call a stale closure.
  const fnRef = useRef(effect);
  fnRef.current = effect;

  useEffect(() => {
    if (!mounted.current) {
      mounted.current = true;
      return;
    }
    const handle = setTimeout(() => { void fnRef.current(); }, delayMs);
    return () => clearTimeout(handle);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, deps);
}
