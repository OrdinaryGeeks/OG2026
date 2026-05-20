import type { EditorProps } from '../registry';
import { GenericEditor } from '../generic/GenericEditor';

interface ScaffoldProps extends EditorProps<unknown> {
  /** Display name of the kind, e.g. "Item Definition". */
  kindLabel: string;
  /**
   * Short, honest description of what a "real" specialized editor here would do
   * once we get to it. Helps reviewers understand intent without grepping.
   */
  futureDescription: string;
}

/**
 * Visual scaffold for non-flagship kinds. We don't pretend a specialized
 * editor exists — we say so plainly, then render the generic schema-driven
 * form so the data is editable today.
 *
 * Why a scaffold and not just `pickEditor` returning Generic?
 *  - Registering a scaffold proves the routing is wired.
 *  - The "future" label sets reviewer expectations.
 *  - Swapping in a real editor is a one-file change with no registry churn.
 */
export function ScaffoldEditor({
  kindLabel,
  futureDescription,
  ...editorProps
}: ScaffoldProps) {
  return (
    <div className="col" style={{ gap: 12 }}>
      <div
        className="card"
        style={{
          background: 'var(--color-bg-elev-2, #1f2330)',
          borderLeft: '3px solid var(--color-accent, #f5b73a)',
        }}
      >
        <div style={{ fontSize: 12, fontWeight: 600 }}>
          Specialized editor for {kindLabel} not yet implemented
        </div>
        <div className="muted" style={{ fontSize: 12, marginTop: 4 }}>
          Using the generic schema-driven form. {futureDescription}
        </div>
      </div>
      <GenericEditor {...editorProps} />
    </div>
  );
}
