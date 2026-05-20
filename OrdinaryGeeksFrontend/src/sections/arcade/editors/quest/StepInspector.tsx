import type { QuestData, QuestStep, QuestStepType } from './types';
import { STEP_TYPES, TARGET_HINTS } from './types';

interface Props {
  step: QuestStep;
  data: QuestData;
  disabled: boolean;
  onChange: (next: QuestStep) => void;
  onDelete: () => void;
}

/**
 * Right-rail panel for a single quest step. Edits id, type, target, count,
 * description, customEventKey (when type='custom'), and the successor step
 * list (`nextStepIds`).
 *
 * Successors are edited as a multi-select pulled from the other steps in the
 * quest. Free-text would let authors type a typo'd id and silently break the
 * graph; a select makes the relationship explicit.
 */
export function StepInspector({ step, data, disabled, onChange, onDelete }: Props) {
  const otherSteps = data.steps.filter((s) => s.id !== step.id);
  const selectedNext = new Set(step.nextStepIds ?? []);

  const toggleNext = (id: string) => {
    const next = new Set(selectedNext);
    if (next.has(id)) next.delete(id);
    else next.add(id);
    onChange({ ...step, nextStepIds: Array.from(next) });
  };

  const isTerminal = (step.nextStepIds ?? []).length === 0;
  const showCount = step.type === 'kill' || step.type === 'collect';
  const showCustomKey = step.type === 'custom';

  return (
    <div className="col" style={{ gap: 12 }}>
      <div className="row">
        <div className="col" style={{ gap: 2 }}>
          <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>
            Step {isTerminal && <span style={{ color: 'var(--color-warning)' }}>· Terminal (rewards fire)</span>}
          </div>
          <h3 style={{ margin: 0 }}>{step.id}</h3>
        </div>
        <div className="spacer" />
        <button className="danger" onClick={onDelete} disabled={disabled} title="Delete this step">
          Delete
        </button>
      </div>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Step id</span>
        <input
          value={step.id}
          onChange={(e) => onChange({ ...step, id: e.target.value })}
          disabled={disabled}
          placeholder="unique within quest"
        />
      </label>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Type</span>
        <select
          value={step.type}
          onChange={(e) => onChange({ ...step, type: e.target.value as QuestStepType })}
          disabled={disabled}
        >
          {STEP_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
        </select>
      </label>

      {!showCustomKey && (
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Target id</span>
          <input
            value={step.targetId ?? ''}
            onChange={(e) => onChange({ ...step, targetId: e.target.value || undefined })}
            disabled={disabled}
            placeholder={TARGET_HINTS[step.type]}
          />
        </label>
      )}

      {showCustomKey && (
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Custom event key</span>
          <input
            value={step.customEventKey ?? ''}
            onChange={(e) => onChange({ ...step, customEventKey: e.target.value || undefined })}
            disabled={disabled}
            placeholder="e.g. tutorial.completed"
          />
        </label>
      )}

      {showCount && (
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Count</span>
          <input
            type="number"
            min={1}
            step={1}
            value={step.count ?? 1}
            onChange={(e) => {
              const n = Math.max(1, Math.floor(Number(e.target.value)));
              onChange({ ...step, count: Number.isFinite(n) ? n : 1 });
            }}
            disabled={disabled}
            style={{ width: 80 }}
          />
        </label>
      )}

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Description (shown in quest log)</span>
        <textarea
          value={step.description ?? ''}
          onChange={(e) => onChange({ ...step, description: e.target.value || undefined })}
          disabled={disabled}
          rows={3}
          maxLength={512}
          placeholder="Talk to Mira at the inn."
          style={{ resize: 'vertical' }}
        />
      </label>

      <div className="col" style={{ gap: 4, fontSize: 12 }}>
        <span className="muted">Successor steps (next on completion)</span>
        {otherSteps.length === 0 ? (
          <span className="muted" style={{ fontSize: 11 }}>No other steps to link to. Add another step first.</span>
        ) : (
          <div className="col" style={{ gap: 2 }}>
            {otherSteps.map((s) => (
              <label key={s.id} className="row" style={{ gap: 6, fontSize: 12 }}>
                <input
                  type="checkbox"
                  checked={selectedNext.has(s.id)}
                  disabled={disabled}
                  onChange={() => toggleNext(s.id)}
                />
                <code>{s.id}</code>
                <span className="muted" style={{ fontSize: 11 }}>· {s.type}</span>
              </label>
            ))}
          </div>
        )}
        <span className="muted" style={{ fontSize: 11 }}>
          {isTerminal
            ? 'No successors → terminal step. Quest rewards fire when this completes.'
            : `${selectedNext.size} successor${selectedNext.size === 1 ? '' : 's'}.`}
        </span>
      </div>
    </div>
  );
}
