import { EnvelopePicker } from './EnvelopePicker';
import type { KindName } from '@arcade/types/api';

interface Props {
  /** Map being edited. */
  value: Record<string, number>;
  /** Replacement-style change handler. */
  onChange: (next: Record<string, number>) => void;
  disabled?: boolean;
  gameSlug?: string;
  /**
   * Kind to filter the picker by. Defaults to StatDefinition since that's
   * what every current caller uses, but callers like ClassDefinition's
   * grantedSkills could re-use this with a different kind when the value
   * type is also numeric.
   */
  kind?: KindName;
  /** Placeholder for the picker's "no selection" option. */
  pickerPlaceholder?: string;
  /** Empty-state hint shown when no rows exist yet. */
  emptyHint?: string;
  /** Step size for the numeric input. Default 1. */
  numericStep?: number;
  /** Add-row button label. Default "+ Add row". */
  addLabel?: string;
}

/**
 * Map editor for the common shape `Record<envelopeId, number>` — used by
 * Item.statBonuses, Class.baseStats, Class.perLevelDelta, and any future
 * "stat-id keyed numeric map" field.
 *
 * Each row is an `EnvelopePicker` + numeric input + remove button. Newly
 * added rows use a `__new_<n>__` placeholder key that gets filtered out
 * by the consumer's `coerce` at save time. The picker's `exclude` set
 * keeps the same envelope from being picked twice.
 *
 * Notes:
 *   - When `gameSlug` is missing (e.g. a cross-game envelope), falls back
 *     to a free-text input. Picker requires game scope.
 *   - Clearing the picker drops the row entirely.
 *   - Numeric input is disabled on placeholder rows since the key isn't
 *     committed yet — saves an awkward state where you've typed a number
 *     against a key that doesn't exist.
 */
export function StatMapEditor({
  value, onChange, disabled, gameSlug,
  kind = 'StatDefinition',
  pickerPlaceholder = '-- pick a stat --',
  emptyHint = '(empty)',
  numericStep = 1,
  addLabel = '+ Add row',
}: Props) {
  const entries = Object.entries(value);

  const setEntry = (oldKey: string | null, newKey: string, amount: number) => {
    const next = { ...value };
    if (oldKey !== null && oldKey !== newKey) delete next[oldKey];
    if (newKey) next[newKey] = amount;
    onChange(next);
  };

  const removeEntry = (key: string) => {
    const { [key]: _omit, ...rest } = value;
    void _omit;
    onChange(rest);
  };

  const addEmptyRow = () => {
    const placeholder = `__new_${Object.keys(value).length}__`;
    if (placeholder in value) return;
    onChange({ ...value, [placeholder]: 0 });
  };

  const usedKeys = new Set(entries.filter(([k]) => !k.startsWith('__new_')).map(([k]) => k));

  return (
    <div className="col" style={{ gap: 8 }}>
      {entries.length === 0 && (
        <span className="muted" style={{ fontSize: 12 }}>{emptyHint}</span>
      )}
      {entries.map(([key, amount]) => {
        const isPlaceholder = key.startsWith('__new_');
        const exclude = new Set(usedKeys);
        if (!isPlaceholder) exclude.delete(key);
        return (
          <div key={key} className="row" style={{ gap: 8, alignItems: 'center' }}>
            <div style={{ flex: '1 1 240px' }}>
              {gameSlug ? (
                <EnvelopePicker
                  gameSlug={gameSlug}
                  kind={kind}
                  value={isPlaceholder ? null : key}
                  disabled={disabled}
                  exclude={exclude}
                  onChange={(next) => {
                    if (next === null) { removeEntry(key); return; }
                    setEntry(key, next, amount);
                  }}
                  placeholder={pickerPlaceholder}
                />
              ) : (
                <input
                  type="text"
                  value={isPlaceholder ? '' : key}
                  disabled={disabled}
                  placeholder="id"
                  onChange={(e) => setEntry(key, e.target.value, amount)}
                  style={{ width: '100%' }}
                />
              )}
            </div>
            <input
              type="number"
              step={numericStep}
              value={amount}
              disabled={disabled || isPlaceholder}
              onChange={(e) => {
                const v = Number.parseFloat(e.target.value);
                setEntry(key, key, Number.isFinite(v) ? v : 0);
              }}
              style={{ width: 100 }}
            />
            <button
              type="button"
              disabled={disabled}
              onClick={() => removeEntry(key)}
              title="Remove"
            >
              ×
            </button>
          </div>
        );
      })}
      <button type="button" disabled={disabled} onClick={addEmptyRow} style={{ alignSelf: 'flex-start' }}>
        {addLabel}
      </button>
    </div>
  );
}

/**
 * Coerce helper for the placeholder-key pattern: drops `__new_*__` entries
 * and ensures only string→number pairs survive. Use this in the editor's
 * `coerce(input)` to normalize map fields on save.
 */
export function dropPlaceholderKeys(input: unknown): Record<string, number> {
  const out: Record<string, number> = {};
  if (typeof input !== 'object' || input === null) return out;
  for (const [k, v] of Object.entries(input)) {
    if (!k || k.startsWith('__new_')) continue;
    if (typeof v === 'number') out[k] = v;
  }
  return out;
}
