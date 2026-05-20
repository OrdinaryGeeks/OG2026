import type { CSSProperties, ReactNode } from 'react';

/**
 * Standard form field row: label above control, optional muted help text
 * below. Used across every specialty editor.
 *
 * <p><strong>Accessibility.</strong> The label is associated with the
 * control via <code>htmlFor</code>. Callers generate an id with
 * <code>useId()</code> in their component, pass it as <code>htmlFor</code>,
 * and put the same id on the underlying input/select.</p>
 *
 * <p>If a caller provides <code>help</code>, the row also assigns the help
 * text an id and exposes it via <code>helpId</code> so the caller can wire
 * <code>aria-describedby</code> on the control. We don't auto-set the
 * attribute because the control is the caller's child — we don't have a
 * handle on it. The caller pattern is:</p>
 *
 * <pre>{@code
 *   const id = useId();
 *   const helpId = `${id}-help`;
 *   <FieldRow htmlFor={id} label="X" help="…" helpId={helpId}>
 *     <input id={id} aria-describedby={helpId} ... />
 *   </FieldRow>
 * }</pre>
 *
 * <p>The redundancy of generating ids in two places is deliberate: it
 * keeps the control fully under the caller's control (some controls are
 * <code>EnvelopePicker</code> wrappers that internally render a select with
 * their own id pattern), at the cost of one extra line per field.</p>
 */
export interface FieldRowProps {
  /** Visible label text. */
  label: string;
  /** If set, rendered as a `htmlFor`-bound `<label>`. Required for proper a11y. */
  htmlFor?: string;
  /** If set, a red asterisk is appended to the label. */
  required?: boolean;
  /** Help text rendered below the control, in muted style. */
  help?: ReactNode;
  /** Optional id for the help span — caller wires `aria-describedby` to it. */
  helpId?: string;
  /** The control. */
  children: ReactNode;
  /** Layout overrides (flex, min-width, etc). */
  style?: CSSProperties;
}

export function FieldRow({
  label, htmlFor, required, help, helpId, children, style,
}: FieldRowProps) {
  return (
    <div className="col" style={{ gap: 4, ...style }}>
      <label
        htmlFor={htmlFor}
        style={{ fontSize: 12, color: 'var(--color-text-muted)' }}
      >
        {label}{required && <span style={{ color: 'var(--color-warning)' }}> *</span>}
      </label>
      {children}
      {help && (
        <span id={helpId} className="muted" style={{ fontSize: 11 }}>
          {help}
        </span>
      )}
    </div>
  );
}
