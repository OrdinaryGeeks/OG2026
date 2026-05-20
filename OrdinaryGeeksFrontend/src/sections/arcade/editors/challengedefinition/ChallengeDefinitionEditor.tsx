import { useMemo } from 'react';
import type { EditorProps } from '../registry';
import { FieldRow } from '@arcade/components/forms/FieldRow';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import { EnvelopePicker } from '@arcade/components/refpicker/EnvelopePicker';
import {
  STEP_FIELDS,
  STEP_TYPES,
  defaultChallengeData,
  defaultStep,
  type ChallengeDefinitionData,
  type ChallengeStep,
  type StepType,
} from './types';

/**
 * Specialty editor for ChallengeDefinition.
 *
 * What the custom UI buys over RJSF:
 *   - **Step type discriminator**: each step's `type` (eventCount / eventOnce
 *     / stat / custom) determines which other fields are meaningful. RJSF
 *     would render every field always; the editor reveals only the ones
 *     `STEP_FIELDS` says are relevant.
 *   - **`scope` slug list**: special-case `'*'` (all games) as a single
 *     "Apply to all games" toggle. Authors think "all games" or "these
 *     specific games" — a chip list rather than a free-text array makes that
 *     mental model explicit.
 *   - **`rewardBonusIds`**: ordered list of BonusDefinition refs. Multi-pick
 *     instead of free text.
 */
export function ChallengeDefinitionEditor({ value, onChange, disabled, gameSlug }: EditorProps<unknown>) {
  const data: ChallengeDefinitionData = useMemo(() => coerce(value), [value]);
  const fieldId = useFieldIds();

  const update = (patch: Partial<ChallengeDefinitionData>) => onChange({ ...data, ...patch });

  const isWildcardScope = data.scope.length === 1 && data.scope[0] === '*';

  const steps = data.steps;
  const updateSteps = (next: ChallengeStep[]) => update({ steps: next });
  const setStep = (i: number, patch: Partial<ChallengeStep>) => {
    const next = [...steps];
    next[i] = { ...next[i]!, ...patch };
    updateSteps(next);
  };
  const moveStep = (i: number, dir: -1 | 1) => {
    const j = i + dir;
    if (j < 0 || j >= steps.length) return;
    const next = [...steps];
    [next[i], next[j]] = [next[j]!, next[i]!];
    updateSteps(next);
  };

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ----- Identity ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Identity</h3>

        <FieldRow htmlFor={fieldId('description')} label="Description">
          <textarea
            id={fieldId('description')}
            maxLength={2048}
            rows={3}
            value={data.description ?? ''}
            disabled={disabled}
            onChange={(e) => update({ description: e.target.value })}
            style={{ width: '100%' }}
          />
        </FieldRow>

        <FieldRow htmlFor={fieldId('expiresAt')} label="Expires at (UTC)">
          <div className="row" style={{ gap: 6, alignItems: 'center' }}>
            <input
              id={fieldId('expiresAt')}
              type="datetime-local"
              value={data.expiresAt ? data.expiresAt.slice(0, 16) : ''}
              disabled={disabled || !data.expiresAt}
              onChange={(e) => {
                if (!e.target.value) update({ expiresAt: null });
                else update({ expiresAt: new Date(e.target.value).toISOString() });
              }}
            />
            <label className="row" style={{ gap: 4, alignItems: 'center', fontSize: 12 }}>
              <input
                type="checkbox"
                checked={data.expiresAt !== null && data.expiresAt !== undefined}
                disabled={disabled}
                onChange={(e) => {
                  if (e.target.checked) {
                    // Default to 7 days out.
                    const d = new Date(); d.setDate(d.getDate() + 7);
                    update({ expiresAt: d.toISOString() });
                  } else {
                    update({ expiresAt: null });
                  }
                }}
              />
              has expiry
            </label>
          </div>
          <span className="muted" style={{ fontSize: 11 }}>
            Leave unchecked for perpetual challenges.
          </span>
        </FieldRow>
      </div>

      {/* ----- Scope ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Scope</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          Which games count toward this challenge. Use "all games" for global
          challenges (e.g. "Play 10 hours across any game").
        </span>
        <div className="row" style={{ gap: 6 }}>
          <button
            type="button"
            disabled={disabled}
            onClick={() => update({ scope: ['*'] })}
            style={{
              padding: '4px 10px',
              fontSize: 12,
              background: isWildcardScope ? 'var(--color-bg-elev-2)' : 'transparent',
              borderColor: isWildcardScope ? 'var(--color-accent)' : 'var(--color-border)',
              borderStyle: 'solid',
              borderWidth: 1,
              borderRadius: 'var(--radius)',
            }}
          >
            All games
          </button>
          <button
            type="button"
            disabled={disabled}
            onClick={() => update({ scope: isWildcardScope ? [] : data.scope })}
            style={{
              padding: '4px 10px',
              fontSize: 12,
              background: !isWildcardScope ? 'var(--color-bg-elev-2)' : 'transparent',
              borderColor: !isWildcardScope ? 'var(--color-accent)' : 'var(--color-border)',
              borderStyle: 'solid',
              borderWidth: 1,
              borderRadius: 'var(--radius)',
            }}
          >
            Specific games
          </button>
        </div>
        {!isWildcardScope && (
          <ScopeList
            scope={data.scope}
            disabled={disabled}
            onChange={(next) => update({ scope: next.length === 0 ? ['*'] : next })}
          />
        )}
      </div>

      {/* ----- Steps ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Steps</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          All steps must complete before the challenge unlocks rewards. At
          least one step is required by schema.
        </span>

        {steps.map((step, i) => {
          const fields = STEP_FIELDS[step.type];
          const meta = STEP_TYPES.find((t) => t.key === step.type);
          return (
            <div
              key={i}
              className="col"
              style={{
                gap: 8,
                padding: 10,
                border: '1px solid var(--color-border)',
                borderRadius: 'var(--radius)',
              }}
            >
              <div className="row" style={{ gap: 6, alignItems: 'center' }}>
                <strong style={{ fontFamily: 'var(--font-mono)', fontSize: 12 }}>#{i + 1}</strong>
                <input
                  type="text"
                  placeholder="step id"
                  value={step.id}
                  disabled={disabled}
                  onChange={(e) => setStep(i, { id: e.target.value })}
                  style={{ flex: '1 1 200px', fontFamily: 'var(--font-mono)' }}
                />
                <button type="button" disabled={disabled || i === 0} onClick={() => moveStep(i, -1)} aria-label={`Move step ${i + 1} up`}>↑</button>
                <button type="button" disabled={disabled || i === steps.length - 1} onClick={() => moveStep(i, 1)} aria-label={`Move step ${i + 1} down`}>↓</button>
                <button type="button" disabled={disabled} onClick={() => updateSteps(steps.filter((_, idx) => idx !== i))} aria-label={`Remove step ${i + 1}`}>×</button>
              </div>

              <FieldRow
                htmlFor={fieldId(`step-${i}-type`)}
                label="Type"
                help={meta?.help}
                helpId={fieldId(`step-${i}-type-help`)}
              >
                <select
                  id={fieldId(`step-${i}-type`)}
                  aria-describedby={fieldId(`step-${i}-type-help`)}
                  value={step.type}
                  disabled={disabled}
                  onChange={(e) => {
                    const newType = e.target.value as StepType;
                    // Clear stale fields when type changes.
                    const cleaned: ChallengeStep = { id: step.id, type: newType, description: step.description };
                    if (STEP_FIELDS[newType].includes('eventKey')) cleaned.eventKey = step.eventKey ?? '';
                    if (STEP_FIELDS[newType].includes('count'))    cleaned.count    = step.count    ?? 1;
                    if (STEP_FIELDS[newType].includes('predicate')) cleaned.predicate = step.predicate ?? {};
                    setStep(i, cleaned);
                  }}
                >
                  {STEP_TYPES.map((t) => (
                    <option key={t.key} value={t.key}>{t.label}</option>
                  ))}
                </select>
              </FieldRow>

              <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
                {fields.includes('eventKey') && (
                  <FieldRow label="Event key" style={{ flex: '1 1 200px' }}>
                    <input
                      type="text"
                      value={step.eventKey ?? ''}
                      disabled={disabled}
                      onChange={(e) => setStep(i, { eventKey: e.target.value })}
                      placeholder="e.g. enemy.killed"
                      style={{ width: '100%', fontFamily: 'var(--font-mono)' }}
                    />
                  </FieldRow>
                )}
                {fields.includes('count') && (
                  <FieldRow label="Count" style={{ flex: '0 0 120px' }}>
                    <input
                      type="number"
                      min={1}
                      step={1}
                      value={step.count ?? 1}
                      disabled={disabled}
                      onChange={(e) => {
                        const v = Number.parseInt(e.target.value, 10);
                        setStep(i, { count: Number.isFinite(v) && v >= 1 ? v : 1 });
                      }}
                      style={{ width: '100%' }}
                    />
                  </FieldRow>
                )}
              </div>

              {fields.includes('predicate') && (
                <FieldRow label="Predicate (JSON)">
                  <textarea
                    rows={4}
                    value={JSON.stringify(step.predicate ?? {}, null, 2)}
                    disabled={disabled}
                    onChange={(e) => {
                      try {
                        const parsed = JSON.parse(e.target.value);
                        if (typeof parsed === 'object' && parsed !== null) {
                          setStep(i, { predicate: parsed as Record<string, unknown> });
                        }
                      } catch { /* let the user finish typing */ }
                    }}
                    style={{ width: '100%', fontFamily: 'var(--font-mono)', fontSize: 12 }}
                  />
                </FieldRow>
              )}

              <FieldRow label="Description (UI text)">
                <input
                  type="text"
                  value={step.description ?? ''}
                  disabled={disabled}
                  maxLength={512}
                  onChange={(e) => setStep(i, { description: e.target.value })}
                  style={{ width: '100%' }}
                />
              </FieldRow>
            </div>
          );
        })}

        <button
          type="button"
          disabled={disabled}
          onClick={() => updateSteps([...steps, { ...defaultStep(), id: `step-${steps.length + 1}` }])}
          style={{ alignSelf: 'flex-start' }}
        >
          + Add step
        </button>
      </div>

      {/* ----- Rewards ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Rewards</h3>

        <FieldRow htmlFor={fieldId('rewardXp')} label="Reward XP">
          <input
            id={fieldId('rewardXp')}
            type="number"
            min={0}
            step={10}
            value={data.rewardXp ?? 0}
            disabled={disabled}
            onChange={(e) => {
              const v = Number.parseInt(e.target.value, 10);
              update({ rewardXp: Number.isFinite(v) && v >= 0 ? v : 0 });
            }}
            style={{ width: 140 }}
          />
        </FieldRow>

        <FieldRow label="Reward bonuses">
          <BonusList
            ids={data.rewardBonusIds ?? []}
            disabled={disabled}
            gameSlug={gameSlug}
            onChange={(next) => update({ rewardBonusIds: next })}
          />
        </FieldRow>
      </div>
    </div>
  );
}

// ---- ScopeList: free-text chip list of game slugs -------------------------

interface ScopeListProps {
  scope: string[];
  disabled?: boolean;
  onChange: (next: string[]) => void;
}

function ScopeList({ scope, disabled, onChange }: ScopeListProps) {
  // Filter out '*' wildcard from the display — wildcard mode is handled at
  // the parent level. Local state is the visible (non-wildcard) entries.
  const visible = scope.filter((s) => s !== '*');
  return (
    <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
      {visible.map((s, i) => (
        <span
          key={i}
          style={{
            padding: '2px 8px',
            background: 'var(--color-bg-elev-2)',
            border: '1px solid var(--color-border)',
            borderRadius: 'var(--radius)',
            fontSize: 12,
            fontFamily: 'var(--font-mono)',
          }}
        >
          {s}
          <button
            type="button"
            disabled={disabled}
            onClick={() => onChange(visible.filter((_, idx) => idx !== i))}
            style={{ marginLeft: 6, fontSize: 11 }}
          >
            ×
          </button>
        </span>
      ))}
      <input
        type="text"
        placeholder="game slug + Enter"
        disabled={disabled}
        onKeyDown={(e) => {
          if (e.key !== 'Enter') return;
          e.preventDefault();
          const t = (e.currentTarget.value || '').trim();
          if (!t || visible.includes(t)) return;
          onChange([...visible, t]);
          e.currentTarget.value = '';
        }}
        style={{ flex: '1 1 160px' }}
      />
    </div>
  );
}

// ---- BonusList: ordered list of BonusDefinition refs ----------------------

interface BonusListProps {
  ids: string[];
  disabled?: boolean;
  gameSlug?: string;
  onChange: (next: string[]) => void;
}

function BonusList({ ids, disabled, gameSlug, onChange }: BonusListProps) {
  // Challenge envelopes are cross-game (gameId null). Without gameSlug we
  // can't show a kind-filtered picker — fall back to free text.
  if (!gameSlug) {
    return (
      <div className="col" style={{ gap: 4 }}>
        {ids.map((id, i) => (
          <div key={i} className="row" style={{ gap: 6 }}>
            <input
              type="text"
              value={id}
              disabled={disabled}
              onChange={(e) => {
                const next = [...ids]; next[i] = e.target.value; onChange(next);
              }}
              style={{ flex: 1, fontFamily: 'var(--font-mono)' }}
            />
            <button type="button" disabled={disabled} onClick={() => onChange(ids.filter((_, idx) => idx !== i))} aria-label={`Remove bonus ${i + 1}`}>×</button>
          </div>
        ))}
        <button type="button" disabled={disabled} onClick={() => onChange([...ids, ''])}
                style={{ alignSelf: 'flex-start' }}>
          + Add bonus
        </button>
      </div>
    );
  }

  // With a gameSlug, use the kind-filtered picker.
  return (
    <div className="col" style={{ gap: 6 }}>
      {ids.map((id, i) => {
        const exclude = new Set(ids.filter((_, j) => j !== i && ids[j]));
        return (
          <div key={i} className="row" style={{ gap: 6, alignItems: 'center' }}>
            <div style={{ flex: 1 }}>
              <EnvelopePicker
                gameSlug={gameSlug}
                kind="BonusDefinition"
                value={id || null}
                disabled={disabled}
                exclude={exclude}
                onChange={(next) => {
                  if (next === null) {
                    onChange(ids.filter((_, idx) => idx !== i));
                    return;
                  }
                  const out = [...ids]; out[i] = next; onChange(out);
                }}
                placeholder="-- pick a bonus --"
              />
            </div>
            <button type="button" disabled={disabled} onClick={() => onChange(ids.filter((_, idx) => idx !== i))} aria-label={`Remove bonus ${i + 1}`}>×</button>
          </div>
        );
      })}
      <button type="button" disabled={disabled} onClick={() => onChange([...ids, ''])}
              style={{ alignSelf: 'flex-start' }}>
        + Add bonus
      </button>
    </div>
  );
}


// ---- coercion ----

function coerce(input: unknown): ChallengeDefinitionData {
  const def = defaultChallengeData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<ChallengeDefinitionData>;

  const scope = Array.isArray(v.scope)
    ? v.scope.filter((s): s is string => typeof s === 'string' && s.length > 0)
    : def.scope;

  const steps: ChallengeStep[] = Array.isArray(v.steps)
    ? v.steps
        .filter((s): s is ChallengeStep =>
          typeof s === 'object' && s !== null
          && typeof (s as ChallengeStep).id === 'string'
          && typeof (s as ChallengeStep).type === 'string'
          && STEP_TYPES.some((t) => t.key === (s as ChallengeStep).type))
        .map((s) => ({
          id: s.id,
          type: s.type,
          eventKey: typeof s.eventKey === 'string' ? s.eventKey : undefined,
          count: typeof s.count === 'number' ? s.count : undefined,
          description: typeof s.description === 'string' ? s.description : undefined,
          predicate: typeof s.predicate === 'object' && s.predicate !== null ? s.predicate : undefined,
        }))
    : [];

  return {
    scope: scope.length > 0 ? scope : ['*'],
    description: typeof v.description === 'string' ? v.description : undefined,
    steps,
    rewardBonusIds: Array.isArray(v.rewardBonusIds)
      ? v.rewardBonusIds.filter((s): s is string => typeof s === 'string')
      : [],
    rewardXp: typeof v.rewardXp === 'number' ? v.rewardXp : 0,
    expiresAt: typeof v.expiresAt === 'string' ? v.expiresAt : null,
  };
}
