import { useEffect, useMemo, useState } from 'react';
import { useFieldIds } from './useFieldIds';

interface Props {
  /**
   * Current value of the `xExtensions` field, or undefined if not set.
   * The component handles both shapes: undefined (not yet authored) and
   * an existing object.
   */
  value: Record<string, unknown> | undefined;

  /**
   * Persists the new value back to the parent. Pass `undefined` to remove
   * the field entirely (kept distinct from `{}` so authors can opt out of
   * the field for envelopes where it would just be noise).
   */
  onChange: (next: Record<string, unknown> | undefined) => void;

  disabled?: boolean;

  /**
   * Notifies the parent when the parse-error state changes. `null` means
   * "valid (or empty)"; a string is the current error message. The parent
   * typically uses this to gate save — saving while a parse error is
   * present would silently discard the in-flight edit, because
   * `onChange` only fires on successful parses.
   */
  onParseErrorChange?: (error: string | null) => void;
}

/**
 * Generic editor for the `xExtensions` field present on every envelope kind.
 *
 * <p><strong>Purpose</strong>: envelopes are strictly validated against
 * their kind schema (additionalProperties: false), so games can't sneak
 * custom fields in without forking the schema. The <code>xExtensions</code>
 * field is the one designated free-form bag — games agree on its shape
 * with their own runtime, and the framework treats it as opaque.</p>
 *
 * <p><strong>UX</strong>: collapsed by default inside a <code>&lt;details&gt;</code>
 * since most envelopes don't need extensions. When expanded, shows a JSON
 * textarea with live parse-error reporting. Empty input (whitespace only)
 * removes the field entirely; an empty object <code>{}</code> keeps the
 * field present but empty (useful as a signal that the author considered
 * extensions and chose nothing).</p>
 *
 * <p><strong>Validation</strong>: client-side parse only. The server's
 * schema validator still enforces that <code>xExtensions</code> is an
 * object (not an array, not a string, etc.) at write time. A malformed
 * JSON input here results in the field being left as-is; the textarea
 * shows the parse error and the parent editor's data is not updated.</p>
 */
export function ExtensionsCard({ value, onChange, disabled, onParseErrorChange }: Props) {
  // Track the raw text the user has typed separately from `value` because
  // intermediate states (mid-keystroke) aren't valid JSON. Resync from
  // upstream changes (e.g. when loading a different envelope) but not on
  // every keystroke.
  const initial = useMemo(
    () => (value === undefined ? '' : JSON.stringify(value, null, 2)),
    // Re-derive only when the upstream identity changes — see comment below.
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [serialize(value)],
  );
  const [text, setText] = useState(initial);
  const [parseError, setParseError] = useState<string | null>(null);
  const fieldId = useFieldIds();

  // Notify the parent whenever the parse-error state changes. We don't call
  // the callback inline from setParseError because some updates are batched
  // by React — an effect on the value avoids missed transitions.
  useEffect(() => {
    onParseErrorChange?.(parseError);
  }, [parseError, onParseErrorChange]);

  // When the upstream `value` changes (e.g. the user navigated to a
  // different envelope and the editor re-mounted), reset the textarea.
  useEffect(() => {
    setText(initial);
    setParseError(null);
  }, [initial]);

  const handleChange = (raw: string) => {
    setText(raw);
    const trimmed = raw.trim();
    if (trimmed === '') {
      setParseError(null);
      onChange(undefined);
      return;
    }
    try {
      const parsed = JSON.parse(trimmed);
      if (parsed === null || typeof parsed !== 'object' || Array.isArray(parsed)) {
        // Per the schema, xExtensions MUST be an object. Authors who type
        // a non-object are told what's wrong rather than having their input
        // silently rejected by the server later.
        setParseError('Must be a JSON object (e.g. { "foo": "bar" }), not an array, string, number, or null.');
        return;
      }
      setParseError(null);
      onChange(parsed as Record<string, unknown>);
    } catch (e) {
      setParseError(e instanceof Error ? e.message : 'Invalid JSON.');
    }
  };

  const hasValue = value !== undefined && Object.keys(value).length > 0;
  const summaryColor = parseError ? 'var(--color-warning)' : undefined;

  return (
    <details
      className="card"
      style={{ marginTop: 8 }}
      open={hasValue || !!parseError}
    >
      <summary
        className="muted"
        style={{ cursor: 'pointer', fontSize: 13, color: summaryColor }}
      >
        Game-specific extensions
        {hasValue && !parseError && ` (${Object.keys(value!).length} ${Object.keys(value!).length === 1 ? 'field' : 'fields'})`}
        {parseError && ' (parse error — fix or clear)'}
      </summary>
      <div className="col" style={{ gap: 8, marginTop: 10 }}>
        <span className="muted" style={{ fontSize: 11 }}>
          Optional free-form data the framework won't touch. Useful when a
          game needs a custom field on this envelope kind. The runtime is
          responsible for interpreting whatever you put here. Leave blank
          to omit the field entirely.
        </span>
        <label htmlFor={fieldId('xExtensions')} className="muted" style={{ fontSize: 11 }}>
          JSON (object)
        </label>
        <textarea
          id={fieldId('xExtensions')}
          value={text}
          disabled={disabled}
          onChange={(e) => handleChange(e.target.value)}
          rows={8}
          spellCheck={false}
          aria-invalid={!!parseError}
          aria-describedby={parseError ? fieldId('xExtensions-error') : undefined}
          style={{
            width: '100%',
            fontFamily: 'var(--font-mono)',
            fontSize: 12,
          }}
          placeholder='{ "customField": "value" }'
        />
        {parseError && (
          <span
            id={fieldId('xExtensions-error')}
            role="alert"
            style={{ color: 'var(--color-warning)', fontSize: 11 }}
          >
            {parseError}
          </span>
        )}
      </div>
    </details>
  );
}

/**
 * Stable identity for `value` for the `useMemo` dep array. Using
 * `JSON.stringify` for this isn't free, but `xExtensions` is small in
 * practice and this avoids accidentally re-deriving from a referentially
 * fresh object that's structurally equal.
 */
function serialize(v: unknown): string {
  if (v === undefined) return '';
  try {
    return JSON.stringify(v);
  } catch {
    return '';
  }
}
