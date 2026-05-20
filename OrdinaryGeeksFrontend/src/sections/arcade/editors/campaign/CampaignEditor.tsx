import { useMemo, useState } from 'react';
import type { EditorProps } from '../registry';
import type { CampaignData, Chapter } from './types';
import { TRIGGER_KIND_LABELS } from './types';
import { ChapterInspector } from './ChapterInspector';

/**
 * Specialty editor for CampaignDefinition envelopes.
 *
 * Layout:
 *   Top:    campaign-level fields (name, description).
 *   Body:   chapter list on the left (selectable, reorderable),
 *           selected-chapter inspector on the right.
 *
 * Why a list rather than a graph: campaigns are *ordered* by schema, not a
 * graph. The runner advances sequentially, with the optional triggerCondition
 * acting as a gate per chapter. Reorder buttons are the right primary action,
 * not edge-dragging.
 */
export function CampaignEditor({ value, onChange, disabled }: EditorProps<unknown>) {
  // Coerce + normalize incoming data.
  const data: CampaignData = useMemo(() => {
    const v = (value as Partial<CampaignData> | null | undefined) ?? null;
    if (!v || !Array.isArray(v.chapters) || v.chapters.length === 0) {
      const seed: Chapter = {
        id: 'chapter-1',
        title: 'New Chapter',
        narrativeText: 'Replace me with the chapter\u2019s opening text.',
      };
      return { name: v?.name, description: v?.description, chapters: [seed] };
    }
    return {
      name: v.name,
      description: v.description,
      chapters: v.chapters as Chapter[],
    };
  }, [value]);

  const [selectedIndex, setSelectedIndex] = useState(0);
  const safeIndex = Math.min(selectedIndex, data.chapters.length - 1);
  const selectedChapter = data.chapters[safeIndex]!;

  const update = (next: CampaignData) => onChange(next as unknown);

  const setHeader = (patch: Partial<CampaignData>) => update({ ...data, ...patch });

  const replaceChapter = (i: number, next: Chapter) => {
    // If the id changed and collides with another chapter, reject.
    if (next.id !== data.chapters[i]!.id && data.chapters.some((c, j) => j !== i && c.id === next.id)) {
      alert(`Chapter id "${next.id}" already exists.`);
      return;
    }
    const arr = data.chapters.slice();
    arr[i] = next;
    update({ ...data, chapters: arr });
  };

  const addChapter = () => {
    if (disabled) return;
    const taken = new Set(data.chapters.map((c) => c.id));
    const id = uniqueId('chapter', taken);
    const ch: Chapter = {
      id,
      title: 'New Chapter',
      narrativeText: 'Replace me with the chapter\u2019s opening text.',
    };
    const next = [...data.chapters, ch];
    update({ ...data, chapters: next });
    setSelectedIndex(next.length - 1);
  };

  const deleteChapter = (i: number) => {
    if (disabled) return;
    if (data.chapters.length <= 1) {
      alert('A campaign needs at least one chapter.');
      return;
    }
    const arr = data.chapters.slice();
    arr.splice(i, 1);
    update({ ...data, chapters: arr });
    setSelectedIndex(Math.max(0, i - 1));
  };

  const moveChapter = (i: number, dir: -1 | 1) => {
    const j = i + dir;
    if (j < 0 || j >= data.chapters.length) return;
    const arr = data.chapters.slice();
    const tmp = arr[i]!;
    arr[i] = arr[j]!;
    arr[j] = tmp;
    update({ ...data, chapters: arr });
    setSelectedIndex(j);
  };

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ---- Campaign header ---- */}
      <div className="card" style={{ background: 'var(--color-bg-elev-2)' }}>
        <div className="col" style={{ gap: 12 }}>
          <strong style={{ fontSize: 13 }}>Campaign</strong>
          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Name</span>
            <input
              value={data.name ?? ''}
              maxLength={128}
              disabled={disabled}
              onChange={(e) => setHeader({ name: e.target.value || undefined })}
              placeholder="Tinker's Hollow"
            />
          </label>
          <label className="col" style={{ gap: 2, fontSize: 12 }}>
            <span className="muted">Description</span>
            <textarea
              value={data.description ?? ''}
              maxLength={2048}
              rows={2}
              disabled={disabled}
              onChange={(e) => setHeader({ description: e.target.value || undefined })}
              style={{ resize: 'vertical' }}
              placeholder="A short pilgrimage of small heroism."
            />
          </label>
        </div>
      </div>

      {/* ---- Chapter list + inspector ---- */}
      <div style={{ display: 'grid', gridTemplateColumns: '280px 1fr', gap: 16, minHeight: 480 }}>
        <div className="card" style={{ background: 'var(--color-bg-elev-2)', padding: 8, overflow: 'auto' }}>
          <div className="col" style={{ gap: 4 }}>
            {data.chapters.map((ch, i) => {
              const isSelected = i === safeIndex;
              const triggerLabel = ch.triggerCondition?.kind
                ? TRIGGER_KIND_LABELS[ch.triggerCondition.kind]
                : null;
              return (
                <button
                  key={ch.id + ':' + i}
                  type="button"
                  onClick={() => setSelectedIndex(i)}
                  style={{
                    textAlign: 'left',
                    padding: 8,
                    background: isSelected ? 'var(--color-bg-elev-1)' : 'transparent',
                    border: `1px solid ${isSelected ? 'var(--color-accent)' : 'transparent'}`,
                    borderRadius: 4,
                    color: 'inherit',
                    cursor: 'pointer',
                  }}
                >
                  <div style={{ display: 'flex', alignItems: 'baseline', gap: 6, fontSize: 13 }}>
                    <span className="muted" style={{ fontSize: 11 }}>#{i + 1}</span>
                    <span style={{ fontWeight: isSelected ? 600 : 400 }}>
                      {ch.title || ch.id}
                    </span>
                  </div>
                  <div className="muted" style={{ fontSize: 11, marginTop: 2 }}>
                    <code>{ch.id}</code>
                    {triggerLabel && (
                      <span style={{ marginLeft: 6 }}>· {triggerLabel}</span>
                    )}
                  </div>
                </button>
              );
            })}
            <button
              type="button"
              onClick={addChapter}
              disabled={disabled}
              style={{ marginTop: 4 }}
            >
              + Add chapter
            </button>
          </div>
        </div>

        <div className="card" style={{ overflow: 'auto' }}>
          <ChapterInspector
            chapter={selectedChapter}
            index={safeIndex}
            total={data.chapters.length}
            disabled={disabled ?? false}
            onChange={(next) => replaceChapter(safeIndex, next)}
            onDelete={() => deleteChapter(safeIndex)}
            onMoveUp={() => moveChapter(safeIndex, -1)}
            onMoveDown={() => moveChapter(safeIndex, 1)}
          />
        </div>
      </div>
    </div>
  );
}

// -------------------------------------------------------------------------
// Helpers
// -------------------------------------------------------------------------
function uniqueId(prefix: string, taken: Set<string>): string {
  for (let i = 1; i < 10000; i++) {
    const candidate = `${prefix}-${i}`;
    if (!taken.has(candidate)) return candidate;
  }
  return `${prefix}-${Date.now().toString(36)}`;
}
