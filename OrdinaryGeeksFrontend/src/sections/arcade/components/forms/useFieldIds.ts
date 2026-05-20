import { useId } from 'react';

/**
 * Returns a function that produces stable per-field ids namespaced under a
 * single React-generated base.
 *
 * <p>Typical use in a specialty editor:</p>
 *
 * <pre>{@code
 *   const fieldId = useFieldIds();
 *   <FieldRow htmlFor={fieldId('displayName')} label="Display name">
 *     <input id={fieldId('displayName')} value={...} />
 *   </FieldRow>
 * }</pre>
 *
 * <p>Beats calling <code>useId()</code> per field by a wide margin: one
 * hook call, deterministic ids for the test surface, and ids are
 * human-readable in DevTools (<code>:r0:-displayName</code> beats
 * <code>:r0:</code>, <code>:r1:</code>, <code>:r2:</code>…).</p>
 */
export function useFieldIds(): (name: string) => string {
  const base = useId();
  return (name) => `${base}-${name}`;
}
