import { useMemo } from 'react';
import type { EditorProps } from '../registry';
import { FieldRow } from '@arcade/components/forms/FieldRow';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import { EnvelopePicker } from '@arcade/components/refpicker/EnvelopePicker';
import {
  DAMAGE_SHAPES,
  DAMAGE_SHAPE_FIELDS,
  FALLOFF_CURVES,
  SHIELDING_SHAPES,
  defaultDamageSpec,
  defaultPercentModifiersSpec,
  defaultShieldingSpec,
  defaultSkillData,
  type CostShape,
  type DamageShape,
  type DamageShapeParams,
  type DamageSpec,
  type FalloffCurve,
  type PercentModifiersSpec,
  type ShieldingShape,
  type ShieldingSpec,
  type SkillDefinitionData,
} from './types';

/**
 * Specialty editor for SkillDefinition.
 *
 * The schema has two real sources of friction that motivate a custom UI:
 *
 * 1. **Discriminated `shapeParams`.** `damage.shape` (single/linear/area/splash)
 *    determines which `shapeParams` fields are meaningful. RJSF would render
 *    every field always; the editor hides irrelevant ones and clears stale
 *    values on shape change so a single→linear→single round-trip doesn't
 *    leave orphan `length`/`width` sitting in the data.
 *
 * 2. **Optional sub-objects with required fields.** Both `damage` and
 *    `shielding` are optional, but each has its OWN required fields if
 *    present. RJSF's "additionalProperties" handling makes this clumsy.
 *    The editor exposes them as toggle-on cards: when a card is toggled
 *    on, the whole sub-object is set to a sensible default; when toggled
 *    off, the sub-object is removed entirely.
 *
 * Cross-envelope refs:
 *   - `cost.statId` → StatDefinition (resource stat: mana, stamina, …)
 *   - `damage.damageTypeId` → DamageType
 *
 * Layout: single scroll, section cards. Skills aren't deep enough to
 * warrant tabs — most authoring sessions touch all the fields.
 */
export function SkillDefinitionEditor({ value, onChange, disabled, gameSlug, envelopeId }: EditorProps<unknown>) {
  const data: SkillDefinitionData = useMemo(() => coerce(value), [value]);
  const fieldId = useFieldIds();

  const update = (patch: Partial<SkillDefinitionData>) => onChange({ ...data, ...patch });
  const updateCost = (patch: Partial<CostShape>) =>
    update({ cost: { ...data.cost, ...patch } });

  return (
    <div className="col" style={{ gap: 16 }}>
      {/* ----- Identity ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Identity</h3>

        <FieldRow htmlFor={fieldId('displayName')} label="Display name" required>
          <input
            id={fieldId('displayName')}
            type="text"
            maxLength={64}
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

        <FieldRow label="Tags">
          <TagsInput
            tags={data.tags ?? []}
            disabled={disabled}
            onChange={(next) => update({ tags: next })}
          />
        </FieldRow>
      </div>

      {/* ----- Prerequisites ----- */}
      <PrerequisitesCard
        prerequisites={data.prerequisites ?? []}
        gameSlug={gameSlug}
        excludeSelf={envelopeId}
        disabled={disabled}
        onChange={(next) => update({ prerequisites: next })}
      />

      {/* ----- Cost & Cooldown ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Cost &amp; cooldown</h3>

        <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
          <FieldRow label="Resource stat" required style={{ flex: '1 1 240px' }}>
            {gameSlug ? (
              <EnvelopePicker
                gameSlug={gameSlug}
                kind="StatDefinition"
                value={data.cost.statId || null}
                disabled={disabled}
                onChange={(next) => updateCost({ statId: next ?? '' })}
                placeholder="-- pick a stat --"
              />
            ) : (
              <input
                type="text"
                value={data.cost.statId}
                disabled={disabled}
                onChange={(e) => updateCost({ statId: e.target.value })}
                placeholder="e.g. mana"
                style={{ width: '100%' }}
              />
            )}
          </FieldRow>

          <FieldRow htmlFor={fieldId('costAmount')} label="Cost amount" required style={{ flex: '0 0 140px' }}>
            <input
              id={fieldId('costAmount')}
              type="number"
              min={0}
              step={1}
              value={data.cost.amount}
              disabled={disabled}
              onChange={(e) => updateCost({ amount: numOr(e.target.value, 0) })}
              style={{ width: '100%' }}
            />
          </FieldRow>

          <FieldRow htmlFor={fieldId('cooldown')} label="Cooldown (s)" required style={{ flex: '0 0 140px' }}>
            <input
              id={fieldId('cooldown')}
              type="number"
              min={0}
              step={0.1}
              value={data.cooldown}
              disabled={disabled}
              onChange={(e) => update({ cooldown: numOr(e.target.value, 0) })}
              style={{ width: '100%' }}
            />
          </FieldRow>
        </div>
      </div>

      {/* ----- Targeting ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Targeting &amp; cast</h3>

        <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
          <FieldRow htmlFor={fieldId('range')} label="Range" style={{ flex: '0 0 140px' }}>
            <input
              id={fieldId('range')}
              type="number"
              min={0}
              step={0.5}
              value={data.range ?? 0}
              disabled={disabled}
              onChange={(e) => update({ range: numOr(e.target.value, 0) })}
              style={{ width: '100%' }}
            />
          </FieldRow>

          <FieldRow htmlFor={fieldId('castTime')} label="Cast time (s)" style={{ flex: '0 0 140px' }}>
            <input
              id={fieldId('castTime')}
              type="number"
              min={0}
              step={0.1}
              value={data.castTime ?? 0}
              disabled={disabled}
              onChange={(e) => update({ castTime: numOr(e.target.value, 0) })}
              style={{ width: '100%' }}
            />
          </FieldRow>

          <FieldRow htmlFor={fieldId('animationKey')} label="Animation key" style={{ flex: '1 1 200px' }}>
            <input
              id={fieldId('animationKey')}
              type="text"
              value={data.animationKey ?? ''}
              disabled={disabled}
              onChange={(e) => update({ animationKey: e.target.value })}
              style={{ width: '100%' }}
            />
          </FieldRow>

          <FieldRow htmlFor={fieldId('projectileRef')} label="Projectile ref" style={{ flex: '1 1 200px' }}>
            <input
              id={fieldId('projectileRef')}
              type="text"
              value={data.projectileRef ?? ''}
              placeholder="Asset path or URL"
              disabled={disabled}
              onChange={(e) => update({ projectileRef: e.target.value })}
              style={{ width: '100%' }}
            />
          </FieldRow>
        </div>
      </div>

      {/* ----- Damage ----- */}
      <ToggleableCard
        title="Damage"
        enabled={data.damage !== undefined}
        disabled={disabled}
        onToggle={(on) => update({ damage: on ? defaultDamageSpec() : undefined })}
        helpOff="Off — utility-only skill (no damage)."
        helpOn="Damage applies on impact."
      >
        {data.damage && (
          <DamageSection
            spec={data.damage}
            disabled={disabled}
            gameSlug={gameSlug}
            onChange={(next) => update({ damage: next })}
          />
        )}
      </ToggleableCard>

      {/* ----- Shielding ----- */}
      <ToggleableCard
        title="Shielding"
        enabled={data.shielding !== undefined}
        disabled={disabled}
        onToggle={(on) => update({ shielding: on ? defaultShieldingSpec() : undefined })}
        helpOff="Off — no defensive effect."
        helpOn="Defensive variant: absorbs incoming damage for a duration."
      >
        {data.shielding && (
          <ShieldingSection
            spec={data.shielding}
            disabled={disabled}
            onChange={(next) => update({ shielding: next })}
          />
        )}
      </ToggleableCard>

      {/*
        Duration divergence warning. The runtime sources "while active"
        duration from percentModifiers.durationSec; shielding.duration is
        a legacy/parallel field that's authored when shielding is enabled.
        When both are present and they differ, the runtime silently
        prefers percentModifiers.durationSec — which is correct but
        surprising if the author thought shielding.duration was driving
        the timer. Warn (don't block) so the author can reconcile or
        decide one is intentional.

        The check uses exact equality. JS numeric equality handles
        `8 === 8.0`; an author whose values differ at the JSON level (say
        a copy-paste typo) gets the warning surfaced.
      */}
      {data.shielding?.duration !== undefined
        && data.percentModifiers?.durationSec !== undefined
        && data.shielding.duration !== data.percentModifiers.durationSec && (
        <div
          role="status"
          className="card"
          style={{
            borderLeft: '3px solid var(--color-warning)',
            padding: 12,
            fontSize: 12,
            color: 'var(--color-warning)',
          }}
        >
          <strong>Duration mismatch:</strong>{' '}
          shielding.duration is {data.shielding.duration}s but
          percentModifiers.durationSec is {data.percentModifiers.durationSec}s.
          The runtime uses percentModifiers.durationSec; if that's not what
          you intended, edit one to match the other.
        </div>
      )}

      {/* ----- Percent modifiers ----- */}
      <ToggleableCard
        title="Percent modifiers"
        enabled={data.percentModifiers !== undefined}
        disabled={disabled}
        onToggle={(on) => update({ percentModifiers: on ? defaultPercentModifiersSpec() : undefined })}
        helpOff="Off — no buff/debuff while active."
        helpOn="Apply multipliers/reductions while the skill is active. Use this for 'reduce incoming damage by 80%' or 'triple outgoing damage for 8 seconds' effects that don't fit the absolute-amount shape of damage/shielding."
      >
        {data.percentModifiers && (
          <PercentModifiersSection
            spec={data.percentModifiers}
            disabled={disabled}
            onChange={(next) => update({ percentModifiers: next })}
          />
        )}
      </ToggleableCard>
    </div>
  );
}

// ---- Damage section -------------------------------------------------------

interface DamageSectionProps {
  spec: DamageSpec;
  disabled?: boolean;
  gameSlug?: string;
  onChange: (next: DamageSpec) => void;
}

function DamageSection({ spec, disabled, gameSlug, onChange }: DamageSectionProps) {
  const fieldId = useFieldIds();
  const update = (patch: Partial<DamageSpec>) => onChange({ ...spec, ...patch });

  /**
   * Switching shapes clears the previous shape's params. Otherwise, a
   * round-trip single→linear→single would leave length/width hanging in the
   * data despite the editor not showing them. The fields the new shape uses
   * are seeded with sensible defaults.
   */
  const updateShape = (shape: DamageShape) => {
    const next: DamageShapeParams = {};
    if (DAMAGE_SHAPE_FIELDS[shape].includes('radius')) next.radius = spec.shapeParams?.radius ?? 5;
    if (DAMAGE_SHAPE_FIELDS[shape].includes('length')) next.length = spec.shapeParams?.length ?? 10;
    if (DAMAGE_SHAPE_FIELDS[shape].includes('width'))  next.width  = spec.shapeParams?.width  ?? 2;
    if (DAMAGE_SHAPE_FIELDS[shape].includes('falloffCurve'))
      next.falloffCurve = spec.shapeParams?.falloffCurve ?? 'none';
    onChange({ ...spec, shape, shapeParams: next });
  };

  const updateParams = (patch: Partial<DamageShapeParams>) =>
    update({ shapeParams: { ...(spec.shapeParams ?? {}), ...patch } });

  const fields = DAMAGE_SHAPE_FIELDS[spec.shape];
  const shapeMeta = DAMAGE_SHAPES.find((s) => s.key === spec.shape);

  return (
    <div className="col" style={{ gap: 12 }}>
      <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
        <FieldRow htmlFor={fieldId('damageAmount')} label="Damage amount" required style={{ flex: '0 0 140px' }}>
          <input
            id={fieldId('damageAmount')}
            type="number"
            step={1}
            value={spec.amount}
            disabled={disabled}
            onChange={(e) => update({ amount: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>

        <FieldRow label="Damage type" required style={{ flex: '1 1 200px' }}>
          {gameSlug ? (
            <EnvelopePicker
              gameSlug={gameSlug}
              kind="DamageType"
              value={spec.damageTypeId || null}
              disabled={disabled}
              onChange={(next) => update({ damageTypeId: next ?? '' })}
              placeholder="-- pick a damage type --"
            />
          ) : (
            <input
              type="text"
              value={spec.damageTypeId}
              disabled={disabled}
              onChange={(e) => update({ damageTypeId: e.target.value })}
              style={{ width: '100%' }}
            />
          )}
        </FieldRow>
      </div>

      <FieldRow
        htmlFor={fieldId('damageShape')}
        label="Shape"
        required
        help={shapeMeta?.help}
        helpId={fieldId('damageShape-help')}
      >
        <select
          id={fieldId('damageShape')}
          aria-describedby={fieldId('damageShape-help')}
          value={spec.shape}
          disabled={disabled}
          onChange={(e) => updateShape(e.target.value as DamageShape)}
        >
          {DAMAGE_SHAPES.map((s) => (
            <option key={s.key} value={s.key}>{s.label}</option>
          ))}
        </select>
      </FieldRow>

      {/* Shape-specific params. Only fields relevant to the current shape are shown. */}
      {fields.length > 0 && (
        <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
          {fields.includes('radius') && (
            <FieldRow label="Radius" style={{ flex: '0 0 120px' }}>
              <input
                type="number"
                min={0}
                step={0.5}
                value={spec.shapeParams?.radius ?? 0}
                disabled={disabled}
                onChange={(e) => updateParams({ radius: numOr(e.target.value, 0) })}
                style={{ width: '100%' }}
              />
            </FieldRow>
          )}
          {fields.includes('length') && (
            <FieldRow label="Length" style={{ flex: '0 0 120px' }}>
              <input
                type="number"
                min={0}
                step={0.5}
                value={spec.shapeParams?.length ?? 0}
                disabled={disabled}
                onChange={(e) => updateParams({ length: numOr(e.target.value, 0) })}
                style={{ width: '100%' }}
              />
            </FieldRow>
          )}
          {fields.includes('width') && (
            <FieldRow label="Width" style={{ flex: '0 0 120px' }}>
              <input
                type="number"
                min={0}
                step={0.5}
                value={spec.shapeParams?.width ?? 0}
                disabled={disabled}
                onChange={(e) => updateParams({ width: numOr(e.target.value, 0) })}
                style={{ width: '100%' }}
              />
            </FieldRow>
          )}
          {fields.includes('falloffCurve') && (
            <FieldRow label="Falloff" style={{ flex: '1 1 200px' }}>
              <select
                value={spec.shapeParams?.falloffCurve ?? 'none'}
                disabled={disabled}
                onChange={(e) => updateParams({ falloffCurve: e.target.value as FalloffCurve })}
              >
                {FALLOFF_CURVES.map((c) => (
                  <option key={c.key} value={c.key}>{c.label}</option>
                ))}
              </select>
            </FieldRow>
          )}
        </div>
      )}
    </div>
  );
}

// ---- Shielding section ----------------------------------------------------

interface ShieldingSectionProps {
  spec: ShieldingSpec;
  disabled?: boolean;
  onChange: (next: ShieldingSpec) => void;
}

function ShieldingSection({ spec, disabled, onChange }: ShieldingSectionProps) {
  const fieldId = useFieldIds();
  const update = (patch: Partial<ShieldingSpec>) => onChange({ ...spec, ...patch });

  const updateShape = (shape: ShieldingShape) => {
    if (shape === 'area') update({ shape, radius: spec.radius ?? 5 });
    else update({ shape, radius: undefined });
  };

  return (
    <div className="col" style={{ gap: 12 }}>
      <FieldRow
        htmlFor={fieldId('shieldingShape')}
        label="Shape"
        required
        help={SHIELDING_SHAPES.find((s) => s.key === spec.shape)?.help}
        helpId={fieldId('shieldingShape-help')}
      >
        <select
          id={fieldId('shieldingShape')}
          aria-describedby={fieldId('shieldingShape-help')}
          value={spec.shape}
          disabled={disabled}
          onChange={(e) => updateShape(e.target.value as ShieldingShape)}
        >
          {SHIELDING_SHAPES.map((s) => (
            <option key={s.key} value={s.key}>{s.label}</option>
          ))}
        </select>
      </FieldRow>

      <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
        {spec.shape === 'area' && (
          <FieldRow label="Radius" style={{ flex: '0 0 120px' }}>
            <input
              type="number"
              min={0}
              step={0.5}
              value={spec.radius ?? 0}
              disabled={disabled}
              onChange={(e) => update({ radius: numOr(e.target.value, 0) })}
              style={{ width: '100%' }}
            />
          </FieldRow>
        )}

        <FieldRow label="Absorb amount" required style={{ flex: '0 0 140px' }}>
          <input
            type="number"
            min={0}
            step={5}
            value={spec.absorbAmount}
            disabled={disabled}
            onChange={(e) => update({ absorbAmount: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>

        <FieldRow label="Duration (s)" style={{ flex: '0 0 140px' }}>
          <input
            type="number"
            min={0}
            step={0.5}
            value={spec.duration ?? 0}
            disabled={disabled}
            onChange={(e) => update({ duration: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
          />
        </FieldRow>
      </div>
    </div>
  );
}

// ---- Percent modifiers section -------------------------------------------

interface PercentModifiersSectionProps {
  spec: PercentModifiersSpec;
  disabled?: boolean;
  onChange: (next: PercentModifiersSpec) => void;
}

/**
 * Editor for the optional `percentModifiers` sub-object on SkillDefinition.
 * Four numeric inputs covering the four canonical multiplier/reduction
 * categories from the schema. Unlike Damage and Shielding this section has
 * no enum-discriminated shape — it's a flat record of optional numbers.
 *
 * <p>UX choice: any field can be cleared with a blank input, which
 * removes that key from the saved object. We do this by tracking which
 * fields are "enabled" (have a defined value); a small checkbox per field
 * would also work but feels heavier than necessary for four inputs.
 * Instead we use the same `numOr` semantics as Damage/Shielding: an empty
 * input writes 0. Authors who want to express "no incoming damage
 * reduction" naturally land on 0 anyway, so we don't need a special
 * "absent" state for this round.</p>
 *
 * <p><strong>Validation note</strong>: the schema bounds
 * <code>incomingDamageReduction</code> to [0..1]. We rely on the
 * <code>max={1}</code> attribute on the input and the server-side
 * validator to enforce that; the client doesn't clamp eagerly because
 * doing so on every keystroke makes typing 0.85 awkward (the user types
 * "1" mid-stream and we clamp to "1.00" rather than letting them finish).</p>
 */
function PercentModifiersSection({ spec, disabled, onChange }: PercentModifiersSectionProps) {
  const update = (patch: Partial<PercentModifiersSpec>) => onChange({ ...spec, ...patch });

  return (
    <div className="col" style={{ gap: 12 }}>
      <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
        <FieldRow label="Incoming damage reduction (0..1)" style={{ flex: '0 0 220px' }}>
          <input
            type="number"
            min={0}
            max={1}
            step={0.05}
            value={spec.incomingDamageReduction ?? 0}
            disabled={disabled}
            onChange={(e) => update({ incomingDamageReduction: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
            aria-label="Incoming damage reduction"
          />
        </FieldRow>

        <FieldRow label="Outgoing damage multiplier" style={{ flex: '0 0 220px' }}>
          <input
            type="number"
            min={0}
            step={0.1}
            value={spec.outgoingDamageMultiplier ?? 1}
            disabled={disabled}
            onChange={(e) => update({ outgoingDamageMultiplier: numOr(e.target.value, 1) })}
            style={{ width: '100%' }}
            aria-label="Outgoing damage multiplier"
          />
        </FieldRow>

        <FieldRow label="Incoming heal multiplier" style={{ flex: '0 0 220px' }}>
          <input
            type="number"
            min={0}
            step={0.1}
            value={spec.incomingHealMultiplier ?? 1}
            disabled={disabled}
            onChange={(e) => update({ incomingHealMultiplier: numOr(e.target.value, 1) })}
            style={{ width: '100%' }}
            aria-label="Incoming heal multiplier"
          />
        </FieldRow>

        <FieldRow label="Duration (s)" style={{ flex: '0 0 140px' }}>
          <input
            type="number"
            min={0}
            step={0.5}
            value={spec.durationSec ?? 0}
            disabled={disabled}
            onChange={(e) => update({ durationSec: numOr(e.target.value, 0) })}
            style={{ width: '100%' }}
            aria-label="Percent modifiers duration"
          />
        </FieldRow>
      </div>

      <span className="muted" style={{ fontSize: 11 }}>
        Identity values (1.0 for multipliers, 0.0 for reduction) mean "no change". A reduction of 0.8 means the player takes 20% of incoming damage. A multiplier of 3.0 triples outgoing damage. Duration is how long the modifiers persist after cast; if omitted, the runtime falls back to shielding.duration or a game-defined default.
      </span>
    </div>
  );
}

// ---- Shared building blocks ----------------------------------------------

interface ToggleableCardProps {
  title: string;
  enabled: boolean;
  disabled?: boolean;
  onToggle: (on: boolean) => void;
  helpOff: string;
  helpOn: string;
  children?: React.ReactNode;
}

/**
 * A card with a single toggle that flips an entire sub-object on/off. When
 * toggled on the parent instantiates a default; when toggled off the parent
 * removes the field entirely. Standard pattern for optional sub-objects
 * with their own required fields — what RJSF can't do cleanly.
 */
function ToggleableCard({
  title, enabled, disabled, onToggle, helpOff, helpOn, children,
}: ToggleableCardProps) {
  return (
    <div className="card col" style={{ gap: 12 }}>
      <div className="row" style={{ alignItems: 'center', gap: 8 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>{title}</h3>
        <span className="spacer" style={{ flex: 1 }} />
        <label className="row" style={{ gap: 6, alignItems: 'center', fontSize: 12 }}>
          <input
            type="checkbox"
            checked={enabled}
            disabled={disabled}
            onChange={(e) => onToggle(e.target.checked)}
          />
          {enabled ? 'Enabled' : 'Disabled'}
        </label>
      </div>
      <span className="muted" style={{ fontSize: 11 }}>
        {enabled ? helpOn : helpOff}
      </span>
      {enabled && children}
    </div>
  );
}


// ---- Prerequisites card --------------------------------------------------

interface PrerequisitesCardProps {
  prerequisites: string[];
  gameSlug?: string;
  /** envelopeId of the current SkillDefinition; excluded from its own picker. */
  excludeSelf?: string;
  disabled?: boolean;
  onChange: (next: string[]) => void;
}

function PrerequisitesCard({
  prerequisites, gameSlug, excludeSelf, disabled, onChange,
}: PrerequisitesCardProps) {
  const add = () => onChange([...prerequisites, '']);
  const remove = (i: number) => onChange(prerequisites.filter((_, idx) => idx !== i));
  const setAt = (i: number, next: string) => {
    const out = [...prerequisites]; out[i] = next; onChange(out);
  };

  return (
    <div className="card col" style={{ gap: 12 }}>
      <h3 style={{ margin: 0, fontSize: 14 }}>Prerequisites</h3>
      <span className="muted" style={{ fontSize: 11 }}>
        Other skills that must be unlocked before this skill can be granted.
        Drives the skill-tree edges in ClassDefinition's Skill Tree view.
        Authoring metadata only — the runtime gates skills via bonuses /
        grants, not via this list.
      </span>
      {prerequisites.length === 0 && (
        <span className="muted" style={{ fontSize: 12 }}>(none)</span>
      )}
      {prerequisites.map((id, i) => {
        // Exclude self + already-picked siblings (so the same skill can't
        // be added twice and a skill can't be its own prerequisite).
        const exclude = new Set(
          prerequisites.filter((_, j) => j !== i && prerequisites[j]),
        );
        if (excludeSelf) exclude.add(excludeSelf);
        return (
          <div key={i} className="row" style={{ gap: 6, alignItems: 'center' }}>
            <div style={{ flex: 1 }}>
              {gameSlug ? (
                <EnvelopePicker
                  gameSlug={gameSlug}
                  kind="SkillDefinition"
                  value={id || null}
                  disabled={disabled}
                  exclude={exclude}
                  onChange={(next) => {
                    if (next === null) { remove(i); return; }
                    setAt(i, next);
                  }}
                  placeholder="-- pick a skill --"
                />
              ) : (
                <input
                  type="text"
                  value={id}
                  disabled={disabled}
                  onChange={(e) => setAt(i, e.target.value)}
                  style={{ width: '100%' }}
                />
              )}
            </div>
            <button type="button" disabled={disabled} onClick={() => remove(i)} aria-label={`Remove prerequisite ${i + 1}`}>×</button>
          </div>
        );
      })}
      <button type="button" disabled={disabled} onClick={add} style={{ alignSelf: 'flex-start' }}>
        + Add prerequisite
      </button>
    </div>
  );
}

function TagsInput({
  tags, disabled, onChange,
}: { tags: string[]; disabled?: boolean; onChange: (next: string[]) => void }) {
  // Ad-hoc inline implementation — same shape as EntityDefinitionEditor's.
  // Kept inline rather than extracted because no third caller exists yet;
  // when one shows up, lift to components/.
  return (
    <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
      {tags.map((t, i) => (
        <span
          key={i}
          style={{
            padding: '2px 8px',
            background: 'var(--color-bg-elev-2)',
            border: '1px solid var(--color-border)',
            borderRadius: 'var(--radius)',
            fontSize: 12,
          }}
        >
          {t}
          <button
            type="button"
            disabled={disabled}
            onClick={() => onChange(tags.filter((_, idx) => idx !== i))}
            style={{ marginLeft: 6, fontSize: 11 }}
          >
            ×
          </button>
        </span>
      ))}
      <input
        type="text"
        placeholder="Add tag and press Enter"
        disabled={disabled}
        onKeyDown={(e) => {
          if (e.key !== 'Enter') return;
          e.preventDefault();
          const t = (e.currentTarget.value || '').trim();
          if (!t || tags.includes(t)) return;
          onChange([...tags, t]);
          e.currentTarget.value = '';
        }}
        style={{ flex: '1 1 200px' }}
      />
    </div>
  );
}

function numOr(raw: string, fallback: number): number {
  const v = Number.parseFloat(raw);
  return Number.isFinite(v) ? v : fallback;
}

// ---- coercion -------------------------------------------------------------

function coerce(input: unknown): SkillDefinitionData {
  const def = defaultSkillData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<SkillDefinitionData>;

  // Cost is required by schema, so coerce to a present-but-empty shape if missing.
  const cost: CostShape = v.cost && typeof v.cost === 'object'
    ? {
        statId: typeof v.cost.statId === 'string' ? v.cost.statId : '',
        amount: typeof v.cost.amount === 'number' ? v.cost.amount : 0,
      }
    : def.cost;

  return {
    displayName: typeof v.displayName === 'string' ? v.displayName : def.displayName,
    description: typeof v.description === 'string' ? v.description : undefined,
    iconRef: typeof v.iconRef === 'string' ? v.iconRef : undefined,
    cost,
    cooldown: typeof v.cooldown === 'number' ? v.cooldown : 0,
    range: typeof v.range === 'number' ? v.range : undefined,
    castTime: typeof v.castTime === 'number' ? v.castTime : undefined,
    animationKey: typeof v.animationKey === 'string' ? v.animationKey : undefined,
    projectileRef: typeof v.projectileRef === 'string' ? v.projectileRef : undefined,
    damage: coerceDamage(v.damage),
    shielding: coerceShielding(v.shielding),
    percentModifiers: coercePercentModifiers(v.percentModifiers),
    tags: Array.isArray(v.tags) ? v.tags.filter((s): s is string => typeof s === 'string') : [],
    prerequisites: Array.isArray(v.prerequisites)
      ? v.prerequisites.filter((s): s is string => typeof s === 'string' && s.length > 0)
      : [],
  };
}

function coerceDamage(input: unknown): DamageSpec | undefined {
  if (typeof input !== 'object' || input === null) return undefined;
  const v = input as Partial<DamageSpec>;
  if (typeof v.amount !== 'number' || typeof v.damageTypeId !== 'string' || typeof v.shape !== 'string') {
    return undefined;
  }
  if (!DAMAGE_SHAPES.some((s) => s.key === v.shape)) return undefined;
  return {
    amount: v.amount,
    damageTypeId: v.damageTypeId,
    shape: v.shape,
    shapeParams: typeof v.shapeParams === 'object' && v.shapeParams !== null ? v.shapeParams : {},
  };
}

function coerceShielding(input: unknown): ShieldingSpec | undefined {
  if (typeof input !== 'object' || input === null) return undefined;
  const v = input as Partial<ShieldingSpec>;
  if (typeof v.shape !== 'string' || typeof v.absorbAmount !== 'number') return undefined;
  if (!SHIELDING_SHAPES.some((s) => s.key === v.shape)) return undefined;
  return {
    shape: v.shape,
    radius: typeof v.radius === 'number' ? v.radius : undefined,
    absorbAmount: v.absorbAmount,
    duration: typeof v.duration === 'number' ? v.duration : undefined,
  };
}

/**
 * Normalize an unknown payload into a valid PercentModifiersSpec, or
 * return undefined if it can't be salvaged. Unlike Damage/Shielding,
 * PercentModifiersSpec has no required fields — an empty object is
 * legal — so the check is shallow: any well-typed numeric property is
 * kept, anything else is dropped. We refuse non-object inputs entirely
 * but accept `{}` (it just round-trips empty).
 */
function coercePercentModifiers(input: unknown): PercentModifiersSpec | undefined {
  if (typeof input !== 'object' || input === null) return undefined;
  const v = input as Partial<PercentModifiersSpec>;
  // Refuse the whole object if NONE of the recognized fields are numeric —
  // it's better to clear an obviously-malformed value than to write back
  // `{}` and surprise the author with a save that drops their data.
  const hasAny = (typeof v.incomingDamageReduction === 'number')
              || (typeof v.outgoingDamageMultiplier === 'number')
              || (typeof v.incomingHealMultiplier === 'number')
              || (typeof v.durationSec === 'number');
  if (!hasAny) return undefined;
  return {
    incomingDamageReduction: typeof v.incomingDamageReduction === 'number' ? v.incomingDamageReduction : undefined,
    outgoingDamageMultiplier: typeof v.outgoingDamageMultiplier === 'number' ? v.outgoingDamageMultiplier : undefined,
    incomingHealMultiplier: typeof v.incomingHealMultiplier === 'number' ? v.incomingHealMultiplier : undefined,
    durationSec: typeof v.durationSec === 'number' ? v.durationSec : undefined,
  };
}
