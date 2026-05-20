import { useQuery } from '@tanstack/react-query';
import { useMemo } from 'react';
import { dataFilesApi } from '@arcade/api/endpoints';
import type { KindName } from '@arcade/types/api';

interface Props {
  gameSlug: string;
  kind: KindName;
  /**
   * Currently selected envelope id, or null. The picker treats null/'' as
   * "no selection" — the caller decides what that means semantically (no
   * drop, end of dialogue, etc.).
   */
  value: string | null;
  onChange: (next: string | null) => void;
  disabled?: boolean;
  placeholder?: string;
  /** Envelope ids to exclude (e.g. self-reference for cycle prevention). */
  exclude?: ReadonlySet<string>;
  /**
   * Optional id propagated to the underlying `<select>`. Set this when the
   * picker is wrapped in a `FieldRow` so the row's label can use `htmlFor`
   * to bind to the control. Falls back to no id.
   */
  inputId?: string;
}

/**
 * Lightweight envelope picker. Loads up to 200 envelopes of a given kind
 * from the same game and renders a native &lt;select&gt;.
 *
 * Why a native select over a typeahead combobox:
 *   - 200 items (the page-size cap) is a fine size for a select.
 *   - Native selects are accessible by default and respect platform UX.
 *   - We can swap to a combobox later if a game ships with thousands of
 *     items and the dropdown becomes a real navigation problem.
 */
export function EnvelopePicker({
  gameSlug, kind, value, onChange, disabled, placeholder, exclude, inputId,
}: Props) {
  const q = useQuery({
    queryKey: ['envelope-picker', gameSlug, kind],
    queryFn: () => dataFilesApi.list(gameSlug, { kind, pageSize: 200 }),
    enabled: !!gameSlug,
    // Picker results don't change often during an editing session — cache hard.
    staleTime: 60_000,
  });

  const options = useMemo(() => {
    const items = q.data?.items ?? [];
    const filtered = exclude ? items.filter((i) => !exclude.has(i.envelopeId)) : items;
    // Sort by name (when present) then envelopeId for stable display.
    return filtered.slice().sort((a, b) => {
      const an = (a.name ?? a.envelopeId).toLowerCase();
      const bn = (b.name ?? b.envelopeId).toLowerCase();
      return an < bn ? -1 : an > bn ? 1 : 0;
    });
  }, [q.data, exclude]);

  // If the current value isn't in the loaded set (e.g. a freshly-typed id, or
  // an envelope soft-deleted out from under us), preserve it as a synthetic
  // option so the user can see what's stored even if they can't pick it again.
  const valueIsKnown = !!value && options.some((o) => o.envelopeId === value);

  return (
    <select
      id={inputId}
      value={value ?? ''}
      onChange={(e) => onChange(e.target.value === '' ? null : e.target.value)}
      disabled={disabled}
      style={{ minWidth: 180 }}
    >
      <option value="">{placeholder ?? '-- none --'}</option>
      {!valueIsKnown && value && (
        <option value={value} style={{ fontStyle: 'italic' }}>
          {value} (not loaded)
        </option>
      )}
      {options.map((o) => (
        <option key={o.envelopeId} value={o.envelopeId}>
          {o.name ? `${o.name} (${o.envelopeId})` : o.envelopeId}
        </option>
      ))}
    </select>
  );
}
