import { useMemo } from 'react';
import type { EditorProps } from '../registry';
import { FieldRow } from '@arcade/components/forms/FieldRow';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import { EnvelopePicker } from '@arcade/components/refpicker/EnvelopePicker';
import {
  EFFECT_FIELDS,
  EFFECT_KINDS,
  STACKING_MODES,
  defaultBonusData,
  defaultEffect,
  type BonusDefinitionData,
  type BonusEffect,
  type BonusEffectKind,
  type StackingMode,
} from './types';

/**
 * Specialty editor for BonusDefinition.
 *
 * What the custom UI buys over RJSF:
 *   - **Effect kind discriminator**: each effect's `kind` determines which
 *     fields are meaningful; only those render. Switching kind clears stale
 *     fields so the data stays consistent. Same pattern as ItemDefinition's
 *     useEffect and SkillDefinition's damage shape.
 *   - **statId / skillId pickers**: rather than free-text ids, the matching
 *     EnvelopePicker is shown for the effect kind that needs it.
 *   - **Permanent vs. timed visualization**: `duration ≤ 0` is "permanent" by
 *     schema convention. The editor surfaces a checkbox for this so authors
 *     don't have to remember the convention.
 */
export function BonusDefinitionEditor({ value, onChange, disabled, gameSlug }: EditorProps<unknown>) {
  const data: BonusDefinitionData = useMemo(() => coerce(value), [value]);
  const fieldId = useFieldIds();

  const update = (patch: Partial<BonusDefinitionData>) => onChange({ ...data, ...patch });

  const effects = data.effects;
  const updateEffects = (next: BonusEffect[]) => update({ effects: next });
  const setEffect = (i: number, patch: Partial<BonusEffect>) => {
    const next = [...effects];
    next[i] = { ...next[i]!, ...patch };
    updateEffects(next);
  };

  const isPermanent = (data.duration ?? 0) <= 0;

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ----- Identity ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Identity</h3>

        <FieldRow htmlFor={fieldId('displayName')} label="Display name" required>
          <input
            id={fieldId('displayName')}
            type="text"
            maxLength={128}
            value={data.displayName}
            disabled={disabled}
            onChange={(e) => update({ displayName: e.target.value })}
            style={{ width: '100%' }}
          />
        </FieldRow>

        <FieldRow htmlFor={fieldId('description')} label="Description">
          <textarea
            id={fieldId('description')}
            maxLength={1024}
            rows={3}
            value={data.description ?? ''}
            disabled={disabled}
            onChange={(e) => update({ description: e.target.value })}
            style={{ width: '100%' }}
          />
        </FieldRow>

        <FieldRow htmlFor={fieldId('iconRef')} label="Icon ref">
          <input
            id={fieldId('iconRef')}
            type="text"
            value={data.iconRef ?? ''}
            placeholder="Asset path or URL"
            disabled={disabled}
            onChange={(e) => update({ iconRef: e.target.value })}
            style={{ width: '100%' }}
          />
        </FieldRow>
      </div>

      {/* ----- Lifetime / stacking ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Lifetime &amp; stacking</h3>

        <div className="row" style={{ gap: 12, flexWrap: 'wrap', alignItems: 'flex-start' }}>
          <FieldRow label="Permanent" style={{ flex: '0 0 auto' }}>
            <label className="row" style={{ gap: 6, alignItems: 'center', fontSize: 13 }}>
              <input
                type="checkbox"
                checked={isPermanent}
                disabled={disabled}
                onChange={(e) => update({ duration: e.target.checked ? 0 : 30 })}
              />
              {isPermanent ? 'Yes' : 'No'}
            </label>
          </FieldRow>

          <FieldRow htmlFor={fieldId('duration')} label="Duration (s)" style={{ flex: '0 0 140px' }}>
            <input
              id={fieldId('duration')}
              type="number"
              min={0}
              step={1}
              value={data.duration ?? 0}
              disabled={disabled || isPermanent}
              onChange={(e) => {
                const v = Number.parseFloat(e.target.value);
                update({ duration: Number.isFinite(v) ? Math.max(0, v) : 0 });
              }}
              style={{ width: '100%' }}
            />
          </FieldRow>

          <FieldRow
            htmlFor={fieldId('stacking')}
            label="Stacking"
            style={{ flex: '1 1 200px' }}
            help={STACKING_MODES.find((m) => m.key === (data.stacking ?? 'replace'))?.help}
            helpId={fieldId('stacking-help')}
          >
            <select
              id={fieldId('stacking')}
              aria-describedby={fieldId('stacking-help')}
              value={data.stacking ?? 'replace'}
              disabled={disabled}
              onChange={(e) => update({ stacking: e.target.value as StackingMode })}
            >
              {STACKING_MODES.map((m) => (
                <option key={m.key} value={m.key}>{m.label}</option>
              ))}
            </select>
          </FieldRow>
        </div>
      </div>

      {/* ----- Effects ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Effects</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          At least one effect is required. Effects apply together when the
          bonus is granted.
        </span>

        {effects.map((eff, i) => {
          const fields = EFFECT_FIELDS[eff.kind];
          const meta = EFFECT_KINDS.find((k) => k.key === eff.kind);

          const updateKind = (kind: BonusEffectKind) => {
            // Clear stale fields on kind change.
            const fresh: BonusEffect = { kind };
            const newFields = EFFECT_FIELDS[kind];
            if (newFields.includes('statId'))    fresh.statId    = eff.statId    ?? '';
            if (newFields.includes('amount'))    fresh.amount    = eff.amount    ?? 1;
            if (newFields.includes('isPercent')) fresh.isPercent = eff.isPercent ?? false;
            if (newFields.includes('skillId'))   fresh.skillId   = eff.skillId   ?? '';
            if (newFields.includes('config'))    fresh.config    = eff.config    ?? {};
            setEffect(i, fresh);
          };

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
                <span className="spacer" style={{ flex: 1 }} />
                <button type="button" disabled={disabled} onClick={() => updateEffects(effects.filter((_, idx) => idx !== i))} aria-label={`Remove effect ${i + 1}`}>×</button>
              </div>

              <FieldRow
                htmlFor={fieldId(`effect-${i}-kind`)}
                label="Kind"
                required
                help={meta?.help}
                helpId={fieldId(`effect-${i}-kind-help`)}
              >
                <select
                  id={fieldId(`effect-${i}-kind`)}
                  aria-describedby={fieldId(`effect-${i}-kind-help`)}
                  value={eff.kind}
                  disabled={disabled}
                  onChange={(e) => updateKind(e.target.value as BonusEffectKind)}
                >
                  {EFFECT_KINDS.map((k) => (
                    <option key={k.key} value={k.key}>{k.label}</option>
                  ))}
                </select>
              </FieldRow>

              <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
                {fields.includes('statId') && (
                  <FieldRow label="Stat" required style={{ flex: '1 1 200px' }}>
                    {gameSlug ? (
                      <EnvelopePicker
                        gameSlug={gameSlug}
                        kind="StatDefinition"
                        value={eff.statId || null}
                        disabled={disabled}
                        onChange={(next) => setEffect(i, { statId: next ?? '' })}
                        placeholder="-- pick a stat --"
                      />
                    ) : (
                      <input
                        type="text"
                        value={eff.statId ?? ''}
                        disabled={disabled}
                        onChange={(e) => setEffect(i, { statId: e.target.value })}
                        style={{ width: '100%' }}
                      />
                    )}
                  </FieldRow>
                )}

                {fields.includes('skillId') && (
                  <FieldRow label="Skill" required style={{ flex: '1 1 200px' }}>
                    {gameSlug ? (
                      <EnvelopePicker
                        gameSlug={gameSlug}
                        kind="SkillDefinition"
                        value={eff.skillId || null}
                        disabled={disabled}
                        onChange={(next) => setEffect(i, { skillId: next ?? '' })}
                        placeholder="-- pick a skill --"
                      />
                    ) : (
                      <input
                        type="text"
                        value={eff.skillId ?? ''}
                        disabled={disabled}
                        onChange={(e) => setEffect(i, { skillId: e.target.value })}
                        style={{ width: '100%' }}
                      />
                    )}
                  </FieldRow>
                )}

                {fields.includes('amount') && (
                  <FieldRow label="Amount" required style={{ flex: '0 0 120px' }}>
                    <input
                      type="number"
                      step={eff.isPercent ? 0.05 : 1}
                      value={eff.amount ?? 0}
                      disabled={disabled}
                      onChange={(e) => {
                        const v = Number.parseFloat(e.target.value);
                        setEffect(i, { amount: Number.isFinite(v) ? v : 0 });
                      }}
                      style={{ width: '100%' }}
                    />
                  </FieldRow>
                )}

                {fields.includes('isPercent') && (
                  <FieldRow label="Percent" style={{ flex: '0 0 100px' }}>
                    <label className="row" style={{ gap: 4, alignItems: 'center', fontSize: 13 }}>
                      <input
                        type="checkbox"
                        checked={eff.isPercent ?? false}
                        disabled={disabled}
                        onChange={(e) => setEffect(i, { isPercent: e.target.checked })}
                      />
                      {eff.isPercent ? '%' : 'flat'}
                    </label>
                  </FieldRow>
                )}
              </div>

              {fields.includes('config') && (
                <FieldRow label="Config (JSON)">
                  <textarea
                    rows={4}
                    value={JSON.stringify(eff.config ?? {}, null, 2)}
                    disabled={disabled}
                    onChange={(e) => {
                      try {
                        const parsed = JSON.parse(e.target.value);
                        if (typeof parsed === 'object' && parsed !== null) {
                          setEffect(i, { config: parsed as Record<string, unknown> });
                        }
                      } catch { /* let the user finish */ }
                    }}
                    style={{ width: '100%', fontFamily: 'var(--font-mono)', fontSize: 12 }}
                  />
                </FieldRow>
              )}
            </div>
          );
        })}

        <button
          type="button"
          disabled={disabled}
          onClick={() => updateEffects([...effects, defaultEffect()])}
          style={{ alignSelf: 'flex-start' }}
        >
          + Add effect
        </button>
      </div>
    </div>
  );
}


// ---- coercion ----

function coerce(input: unknown): BonusDefinitionData {
  const def = defaultBonusData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<BonusDefinitionData>;

  const effects: BonusEffect[] = Array.isArray(v.effects)
    ? v.effects
        .filter((e): e is BonusEffect =>
          typeof e === 'object' && e !== null
          && typeof (e as BonusEffect).kind === 'string'
          && EFFECT_KINDS.some((k) => k.key === (e as BonusEffect).kind))
        .map((e) => ({
          kind: e.kind,
          statId: typeof e.statId === 'string' ? e.statId : undefined,
          amount: typeof e.amount === 'number' ? e.amount : undefined,
          isPercent: typeof e.isPercent === 'boolean' ? e.isPercent : undefined,
          skillId: typeof e.skillId === 'string' ? e.skillId : undefined,
          config: typeof e.config === 'object' && e.config !== null ? e.config : undefined,
        }))
    : [];

  return {
    displayName: typeof v.displayName === 'string' ? v.displayName : def.displayName,
    description: typeof v.description === 'string' ? v.description : undefined,
    iconRef: typeof v.iconRef === 'string' ? v.iconRef : undefined,
    duration: typeof v.duration === 'number' ? v.duration : 0,
    stacking: STACKING_MODES.some((m) => m.key === v.stacking) ? (v.stacking as StackingMode) : 'replace',
    effects,
  };
}
