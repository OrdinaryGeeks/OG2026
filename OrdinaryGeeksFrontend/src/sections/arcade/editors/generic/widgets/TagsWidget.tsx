import { useState, type KeyboardEvent } from 'react';
import type { WidgetProps } from '@rjsf/utils';

export function TagsWidget(props: WidgetProps) {
  const { id, value, onChange, disabled, readonly } = props;
  const tags = (value as string[] | undefined) ?? [];
  const [draft, setDraft] = useState('');

  const commit = () => {
    const t = draft.trim();
    if (!t) return;
    if (tags.includes(t)) { setDraft(''); return; }
    onChange([...tags, t]);
    setDraft('');
  };

  const onKey = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter' || e.key === ',') {
      e.preventDefault();
      commit();
    } else if (e.key === 'Backspace' && draft === '' && tags.length > 0) {
      onChange(tags.slice(0, -1));
    }
  };

  const remove = (t: string) => onChange(tags.filter((x) => x !== t));

  return (
    <div
      className="row"
      style={{ flexWrap: 'wrap', gap: 6, padding: 6, border: '1px solid var(--color-border)', borderRadius: 'var(--radius)', background: 'var(--color-input-bg)' }}
    >
      {tags.map((t) => (
        <span
          key={t}
          style={{
            display: 'inline-flex',
            alignItems: 'center',
            gap: 4,
            padding: '2px 8px',
            background: 'var(--color-bg-elev-2)',
            borderRadius: 999,
            fontSize: 12,
          }}
        >
          {t}
          {!disabled && !readonly && (
            <button
              type="button"
              onClick={() => remove(t)}
              style={{ all: 'unset', cursor: 'pointer', color: 'var(--color-text-muted)' }}
              aria-label={`Remove ${t}`}
            >
              ×
            </button>
          )}
        </span>
      ))}
      <input
        id={id}
        type="text"
        value={draft}
        onChange={(e) => setDraft(e.target.value)}
        onKeyDown={onKey}
        onBlur={commit}
        disabled={disabled || readonly}
        placeholder={tags.length === 0 ? 'add tags…' : ''}
        style={{ flex: 1, minWidth: 80, border: 'none', background: 'transparent', padding: 2 }}
      />
    </div>
  );
}
