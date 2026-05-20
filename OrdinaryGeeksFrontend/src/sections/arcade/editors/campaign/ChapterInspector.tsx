import type { Chapter, PerWorldMessage, TriggerKind } from './types';
import { TRIGGER_KINDS, TRIGGER_KIND_LABELS, TRIGGER_VALUE_HINTS } from './types';

interface Props {
  chapter: Chapter;
  index: number;
  total: number;
  disabled: boolean;
  onChange: (next: Chapter) => void;
  onDelete: () => void;
  onMoveUp: () => void;
  onMoveDown: () => void;
}

/**
 * Right-pane inspector for one chapter.
 *
 * The two non-trivial bits:
 *   1. triggerCondition is `{kind, value}` — `kind` drives the placeholder text
 *      on `value`. We don't validate value's content (a quest id with typos
 *      isn't catchable here without a sibling-envelope picker, which is a
 *      bigger project).
 *   2. perWorldMessages is an array of {worldKey, message}. The schema
 *      preserves it; we surface a small editor — add/remove/edit rows — so
 *      multi-world flavor can be authored without dropping to JSON.
 */
export function ChapterInspector({
  chapter, index, total, disabled, onChange, onDelete, onMoveUp, onMoveDown,
}: Props) {
  const trigger = chapter.triggerCondition ?? {};
  const triggerKind = trigger.kind;

  const setTriggerKind = (k: TriggerKind | '') => {
    if (k === '') {
      // Clearing the kind effectively clears the whole condition.
      const { triggerCondition: _drop, ...rest } = chapter;
      void _drop;
      onChange(rest);
    } else {
      onChange({ ...chapter, triggerCondition: { ...trigger, kind: k } });
    }
  };

  const setTriggerValue = (val: string) => {
    onChange({ ...chapter, triggerCondition: { ...trigger, value: val || undefined } });
  };

  const addPerWorldMessage = () => {
    const next: PerWorldMessage = { worldKey: '', message: '' };
    onChange({ ...chapter, perWorldMessages: [...(chapter.perWorldMessages ?? []), next] });
  };

  const updatePerWorldMessage = (i: number, patch: Partial<PerWorldMessage>) => {
    const arr = (chapter.perWorldMessages ?? []).slice();
    arr[i] = { ...arr[i]!, ...patch };
    onChange({ ...chapter, perWorldMessages: arr });
  };

  const removePerWorldMessage = (i: number) => {
    const arr = (chapter.perWorldMessages ?? []).slice();
    arr.splice(i, 1);
    onChange({
      ...chapter,
      perWorldMessages: arr.length > 0 ? arr : undefined,
    });
  };

  return (
    <div className="col" style={{ gap: 12 }}>
      <div className="row">
        <div className="col" style={{ gap: 2 }}>
          <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>
            Chapter {index + 1} of {total}
          </div>
          <h3 style={{ margin: 0 }}>{chapter.title || chapter.id}</h3>
        </div>
        <div className="spacer" />
        <button onClick={onMoveUp} disabled={disabled || index === 0} title="Move chapter up" aria-label="Move chapter up">↑</button>
        <button onClick={onMoveDown} disabled={disabled || index === total - 1} title="Move chapter down" aria-label="Move chapter down">↓</button>
        <button className="danger" onClick={onDelete} disabled={disabled || total <= 1} title={total <= 1 ? 'A campaign needs at least one chapter' : 'Delete chapter'}>
          Delete
        </button>
      </div>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Chapter id</span>
        <input
          value={chapter.id}
          disabled={disabled}
          onChange={(e) => onChange({ ...chapter, id: e.target.value })}
          placeholder="unique within campaign"
        />
      </label>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Title</span>
        <input
          value={chapter.title ?? ''}
          maxLength={128}
          disabled={disabled}
          onChange={(e) => onChange({ ...chapter, title: e.target.value || undefined })}
          placeholder="Arrival"
        />
      </label>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">Narrative text *</span>
        <textarea
          value={chapter.narrativeText}
          maxLength={8192}
          rows={5}
          disabled={disabled}
          onChange={(e) => onChange({ ...chapter, narrativeText: e.target.value })}
          style={{ resize: 'vertical' }}
          placeholder="The road ends at a wooden sign: TINKER'S HOLLOW. The wind picks up."
        />
      </label>

      {/* ---- Trigger condition ---- */}
      <div className="col" style={{ gap: 4, fontSize: 12 }}>
        <span className="muted">Trigger</span>
        <div className="row" style={{ gap: 8 }}>
          <select
            value={triggerKind ?? ''}
            disabled={disabled}
            onChange={(e) => setTriggerKind((e.target.value || '') as TriggerKind | '')}
            style={{ minWidth: 160 }}
          >
            <option value="">(no trigger)</option>
            {TRIGGER_KINDS.map((k) => (
              <option key={k} value={k}>{TRIGGER_KIND_LABELS[k]}</option>
            ))}
          </select>
          {triggerKind && (
            <input
              value={trigger.value ?? ''}
              disabled={disabled}
              placeholder={TRIGGER_VALUE_HINTS[triggerKind]}
              onChange={(e) => setTriggerValue(e.target.value)}
              style={{ flex: 1, fontFamily: triggerKind === 'playerLevel' ? undefined : 'var(--font-mono)' }}
            />
          )}
        </div>
        <span className="muted" style={{ fontSize: 11 }}>
          {triggerKind
            ? 'CampaignRunner advances to this chapter when the trigger fires.'
            : 'Without a trigger, this chapter is reachable only via the campaign\'s sequential advance.'}
        </span>
      </div>

      {/* ---- Map / scaling / per-player ---- */}
      <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
        <label className="col" style={{ gap: 2, fontSize: 12, flex: 1, minWidth: 180 }}>
          <span className="muted">Map id</span>
          <input
            value={chapter.mapId ?? ''}
            disabled={disabled}
            onChange={(e) => onChange({ ...chapter, mapId: e.target.value || null })}
            placeholder="(no map change)"
            style={{ fontFamily: 'var(--font-mono)' }}
          />
        </label>
        <label className="col" style={{ gap: 2, fontSize: 12, flex: 1, minWidth: 180 }}>
          <span className="muted">Scaling rubric id</span>
          <input
            value={chapter.scalingRubricId ?? ''}
            disabled={disabled}
            onChange={(e) => onChange({ ...chapter, scalingRubricId: e.target.value || null })}
            placeholder="(none)"
            style={{ fontFamily: 'var(--font-mono)' }}
          />
        </label>
      </div>

      <label className="row" style={{ gap: 6, fontSize: 12, alignItems: 'center' }}>
        <input
          type="checkbox"
          checked={chapter.perPlayerInCoop !== false}    // default true
          disabled={disabled}
          onChange={(e) => onChange({ ...chapter, perPlayerInCoop: e.target.checked })}
        />
        Track per-player in co-op
        <span className="muted" style={{ fontSize: 11, marginLeft: 4 }}>
          (late joiners see chapters they personally haven't seen)
        </span>
      </label>

      {/* ---- Per-world messages ---- */}
      <div className="col" style={{ gap: 4, fontSize: 12 }}>
        <div className="row">
          <span className="muted">Per-world messages</span>
          <span className="muted" style={{ fontSize: 11 }}>
            (optional, for multi-world campaigns)
          </span>
        </div>
        {(chapter.perWorldMessages ?? []).map((m, i) => (
          <div key={i} className="row" style={{ gap: 4, alignItems: 'flex-start' }}>
            <input
              value={m.worldKey}
              disabled={disabled}
              placeholder="world key"
              onChange={(e) => updatePerWorldMessage(i, { worldKey: e.target.value })}
              style={{ width: 120, fontFamily: 'var(--font-mono)' }}
            />
            <textarea
              value={m.message}
              disabled={disabled}
              maxLength={4096}
              rows={2}
              placeholder="Flavor text shown when this chapter starts in this world."
              onChange={(e) => updatePerWorldMessage(i, { message: e.target.value })}
              style={{ flex: 1, resize: 'vertical' }}
            />
            <button
              type="button"
              onClick={() => removePerWorldMessage(i)}
              disabled={disabled}
              title="Delete message"
              aria-label={`Delete per-world message ${i + 1}`}
              style={{ padding: '2px 8px' }}
            >
              ×
            </button>
          </div>
        ))}
        <div className="row">
          <button type="button" onClick={addPerWorldMessage} disabled={disabled}>
            + Add per-world message
          </button>
        </div>
      </div>
    </div>
  );
}
