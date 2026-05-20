import { useMemo } from 'react';
import type { EditorProps } from '../registry';
import { FieldRow } from '@arcade/components/forms/FieldRow';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import { EnvelopePicker } from '@arcade/components/refpicker/EnvelopePicker';
import { StatMapEditor, dropPlaceholderKeys } from '@arcade/components/refpicker/StatMapEditor';
import {
  ITEM_CATEGORIES,
  ITEM_RARITIES,
  MODEL_KINDS,
  USE_EFFECT_KINDS,
  defaultItemData,
  defaultUseEffect,
  type ItemCategory,
  type ItemDefinitionData,
  type ItemRarity,
  type ModelKind,
  type ModelRef,
  type UseEffect,
  type UseEffectKind,
} from './types';

/**
 * Specialty editor for ItemDefinition.
 *
 * What the custom UI buys over RJSF:
 *
 * 1. **Category-driven `armorTypeId` field**. The schema permits the field on
 *    every item but it's only meaningful for armor. The editor reveals the
 *    ArmorType picker only when category === 'armor', and warns if an armor
 *    item lacks an armorTypeId — schema doesn't enforce this conditionally,
 *    but the runtime relies on it.
 *
 * 2. **`statBonuses` map editor**. The schema is a `Record<string, number>`
 *    keyed by statId. RJSF's additionalProperties UI lets you type any string
 *    as a key — error-prone. The editor uses an EnvelopePicker so authors
 *    select existing StatDefinitions and can't fat-finger an id.
 *
 * 3. **Discriminated `useEffect.config`**. Like SkillDefinition's damage
 *    shape: the kind dropdown determines which config fields are meaningful;
 *    the editor offers structured fields for the known kinds and falls back
 *    to a JSON textarea for `custom`.
 *
 * Layout: section cards in a single scroll. ItemDefinition isn't deep enough
 * to justify tabs — most fields fit on one screen, and the conditional ones
 * appear inline rather than across a tab boundary.
 */
export function ItemDefinitionEditor({ value, onChange, disabled, gameSlug }: EditorProps<unknown>) {
  const data: ItemDefinitionData = useMemo(() => coerce(value), [value]);
  const fieldId = useFieldIds();

  const update = (patch: Partial<ItemDefinitionData>) => onChange({ ...data, ...patch });
  const updateModel = (patch: Partial<ModelRef>) =>
    update({ modelRef: { ...(data.modelRef ?? {}), ...patch } });

  // Hint when armor is missing its required armorTypeId.
  const armorMissingType = data.category === 'armor' && !data.armorTypeId;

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

        <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
          <FieldRow
            htmlFor={fieldId('category')}
            label="Category"
            required
            style={{ flex: '1 1 200px' }}
            help={ITEM_CATEGORIES.find((c) => c.key === data.category)?.help}
            helpId={fieldId('category-help')}
          >
            <select
              id={fieldId('category')}
              aria-describedby={fieldId('category-help')}
              value={data.category}
              disabled={disabled}
              onChange={(e) => update({ category: e.target.value as ItemCategory })}
            >
              {ITEM_CATEGORIES.map((c) => (
                <option key={c.key} value={c.key}>{c.label}</option>
              ))}
            </select>
          </FieldRow>

          <FieldRow htmlFor={fieldId('rarity')} label="Rarity" style={{ flex: '0 0 160px' }}>
            <select
              id={fieldId('rarity')}
              value={data.rarity ?? 'common'}
              disabled={disabled}
              onChange={(e) => update({ rarity: e.target.value as ItemRarity })}
            >
              {ITEM_RARITIES.map((r) => (
                <option key={r.key} value={r.key}>{r.label}</option>
              ))}
            </select>
          </FieldRow>
        </div>

        <FieldRow label="Tags">
          <TagsInput
            tags={data.tags ?? []}
            disabled={disabled}
            onChange={(next) => update({ tags: next })}
          />
        </FieldRow>
      </div>

      {/* ----- Visuals ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Visuals</h3>

        <FieldRow label="Icon ref">
          <input
            type="text"
            value={data.iconRef ?? ''}
            placeholder="Asset path or URL"
            disabled={disabled}
            onChange={(e) => update({ iconRef: e.target.value })}
            style={{ width: '100%' }}
          />
        </FieldRow>

        <FieldRow label="Model ref">
          <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
            <input
              type="text"
              placeholder="Asset path or URL"
              value={data.modelRef?.path ?? ''}
              disabled={disabled}
              onChange={(e) => updateModel({ path: e.target.value })}
              style={{ flex: '1 1 240px' }}
            />
            <select
              value={data.modelRef?.kind ?? 'fbx'}
              disabled={disabled}
              onChange={(e) => updateModel({ kind: e.target.value as ModelKind })}
            >
              {MODEL_KINDS.map((m) => (
                <option key={m.key} value={m.key}>{m.label}</option>
              ))}
            </select>
          </div>
        </FieldRow>
      </div>

      {/* ----- Inventory & economy ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Inventory &amp; economy</h3>

        <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
          <FieldRow label="Stackable" style={{ flex: '0 0 100px' }}>
            <label className="row" style={{ gap: 6, alignItems: 'center', fontSize: 13 }}>
              <input
                type="checkbox"
                checked={data.stackable ?? false}
                disabled={disabled}
                onChange={(e) => {
                  const stackable = e.target.checked;
                  // When toggling off, force maxStack back to 1 — the schema
                  // default — so the data stays consistent with stackable=false.
                  update({ stackable, maxStack: stackable ? (data.maxStack ?? 99) : 1 });
                }}
              />
              {data.stackable ? 'Yes' : 'No'}
            </label>
          </FieldRow>

          <FieldRow htmlFor={fieldId('maxStack')} label="Max stack" style={{ flex: '0 0 120px' }}>
            <input
              id={fieldId('maxStack')}
              type="number"
              min={1}
              step={1}
              value={data.maxStack ?? 1}
              disabled={disabled || !data.stackable}
              onChange={(e) => update({ maxStack: Math.max(1, Math.round(numOr(e.target.value, 1))) })}
              style={{ width: '100%' }}
            />
          </FieldRow>

          <FieldRow htmlFor={fieldId('vendorValue')} label="Vendor value" style={{ flex: '0 0 140px' }}>
            <input
              id={fieldId('vendorValue')}
              type="number"
              min={0}
              step={1}
              value={data.value ?? 0}
              disabled={disabled}
              onChange={(e) => update({ value: numOr(e.target.value, 0) })}
              style={{ width: '100%' }}
            />
          </FieldRow>
        </div>
      </div>

      {/* ----- Armor (conditional) ----- */}
      {data.category === 'armor' && (
        <div
          className="card col"
          style={{
            gap: 12,
            borderColor: armorMissingType ? 'var(--color-warning)' : undefined,
          }}
        >
          <h3 style={{ margin: 0, fontSize: 14 }}>Armor</h3>

          <FieldRow label="Armor type" required>
            <div className="col" style={{ gap: 4 }}>
              {gameSlug ? (
                <EnvelopePicker
                  gameSlug={gameSlug}
                  kind="ArmorType"
                  value={data.armorTypeId || null}
                  disabled={disabled}
                  onChange={(next) => update({ armorTypeId: next ?? undefined })}
                  placeholder="-- pick an armor type --"
                />
              ) : (
                <input
                  type="text"
                  value={data.armorTypeId ?? ''}
                  disabled={disabled}
                  onChange={(e) => update({ armorTypeId: e.target.value || undefined })}
                  style={{ width: '100%' }}
                />
              )}
              {armorMissingType && (
                <span style={{ color: 'var(--color-warning)', fontSize: 11 }}>
                  Armor items must reference an ArmorType — runtime damage mitigation depends on it.
                </span>
              )}
            </div>
          </FieldRow>
        </div>
      )}

      {/* ----- Stat bonuses ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Stat bonuses</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          Flat bonuses applied while equipped (or on consume, depending on category).
          Pick stats by id — the runtime applies the matching numeric delta.
        </span>
        <StatMapEditor
          value={data.statBonuses ?? {}}
          disabled={disabled}
          gameSlug={gameSlug}
          onChange={(next) => update({ statBonuses: next })}
          emptyHint="(no bonuses)"
          addLabel="+ Add bonus"
        />
      </div>

      {/* ----- Use effect ----- */}
      <ToggleableCard
        title="Use effect"
        enabled={data.useEffect !== undefined}
        disabled={disabled}
        onToggle={(on) => update({ useEffect: on ? defaultUseEffect() : undefined })}
        helpOff="Off — item has no on-use behavior. Equippables and quest items typically leave this off."
        helpOn="Effect dispatched when the player uses or consumes this item."
      >
        {data.useEffect && (
          <UseEffectSection
            spec={data.useEffect}
            disabled={disabled}
            gameSlug={gameSlug}
            onChange={(next) => update({ useEffect: next })}
          />
        )}
      </ToggleableCard>
    </div>
  );
}

// ---- Use effect section ---------------------------------------------------

interface UseEffectSectionProps {
  spec: UseEffect;
  disabled?: boolean;
  gameSlug?: string;
  onChange: (next: UseEffect) => void;
}

function UseEffectSection({ spec, disabled, gameSlug, onChange }: UseEffectSectionProps) {
  const fieldId = useFieldIds();
  const update = (patch: Partial<UseEffect>) => onChange({ ...spec, ...patch });

  // Reset config on kind change. Each kind seeds different defaults.
  const updateKind = (kind: UseEffectKind) => {
    let config: Record<string, unknown> = {};
    if (kind === 'heal')      config = { amount: 25 };
    if (kind === 'buff')      config = { statId: '', amount: 5, duration: 30 };
    if (kind === 'skillCast') config = { skillId: '' };
    // 'custom' starts empty — schema is additionalProperties: true.
    onChange({ kind, config });
  };

  const updateConfig = (patch: Record<string, unknown>) =>
    update({ config: { ...(spec.config ?? {}), ...patch } });

  const config = spec.config ?? {};
  const kindMeta = USE_EFFECT_KINDS.find((k) => k.key === spec.kind);

  return (
    <div className="col" style={{ gap: 12 }}>
      <FieldRow
        htmlFor={fieldId('useEffectKind')}
        label="Effect kind"
        required
        help={kindMeta?.help}
        helpId={fieldId('useEffectKind-help')}
      >
        <select
          id={fieldId('useEffectKind')}
          aria-describedby={fieldId('useEffectKind-help')}
          value={spec.kind ?? 'heal'}
          disabled={disabled}
          onChange={(e) => updateKind(e.target.value as UseEffectKind)}
        >
          {USE_EFFECT_KINDS.map((k) => (
            <option key={k.key} value={k.key}>{k.label}</option>
          ))}
        </select>
      </FieldRow>

      {/* Kind-specific config fields. Custom falls back to JSON. */}
      {spec.kind === 'heal' && (
        <FieldRow htmlFor={fieldId('healAmount')} label="Heal amount" required>
          <input
            id={fieldId('healAmount')}
            type="number"
            min={0}
            step={1}
            value={(config.amount as number | undefined) ?? 0}
            disabled={disabled}
            onChange={(e) => updateConfig({ amount: numOr(e.target.value, 0) })}
            style={{ width: 140 }}
          />
        </FieldRow>
      )}

      {spec.kind === 'buff' && (
        <div className="row" style={{ gap: 12, flexWrap: 'wrap' }}>
          <FieldRow label="Stat to buff" required style={{ flex: '1 1 200px' }}>
            {gameSlug ? (
              <EnvelopePicker
                gameSlug={gameSlug}
                kind="StatDefinition"
                value={(config.statId as string | undefined) || null}
                disabled={disabled}
                onChange={(next) => updateConfig({ statId: next ?? '' })}
                placeholder="-- pick a stat --"
              />
            ) : (
              <input
                type="text"
                value={(config.statId as string | undefined) ?? ''}
                disabled={disabled}
                onChange={(e) => updateConfig({ statId: e.target.value })}
                style={{ width: '100%' }}
              />
            )}
          </FieldRow>
          <FieldRow label="Bonus amount" required style={{ flex: '0 0 120px' }}>
            <input
              type="number"
              step={1}
              value={(config.amount as number | undefined) ?? 0}
              disabled={disabled}
              onChange={(e) => updateConfig({ amount: numOr(e.target.value, 0) })}
              style={{ width: '100%' }}
            />
          </FieldRow>
          <FieldRow label="Duration (s)" required style={{ flex: '0 0 120px' }}>
            <input
              type="number"
              min={0}
              step={1}
              value={(config.duration as number | undefined) ?? 0}
              disabled={disabled}
              onChange={(e) => updateConfig({ duration: numOr(e.target.value, 0) })}
              style={{ width: '100%' }}
            />
          </FieldRow>
        </div>
      )}

      {spec.kind === 'skillCast' && (
        <FieldRow label="Skill" required>
          {gameSlug ? (
            <EnvelopePicker
              gameSlug={gameSlug}
              kind="SkillDefinition"
              value={(config.skillId as string | undefined) || null}
              disabled={disabled}
              onChange={(next) => updateConfig({ skillId: next ?? '' })}
              placeholder="-- pick a skill --"
            />
          ) : (
            <input
              type="text"
              value={(config.skillId as string | undefined) ?? ''}
              disabled={disabled}
              onChange={(e) => updateConfig({ skillId: e.target.value })}
              style={{ width: '100%' }}
            />
          )}
        </FieldRow>
      )}

      {spec.kind === 'custom' && (
        <FieldRow label="Config (JSON)">
          <textarea
            rows={6}
            value={JSON.stringify(config, null, 2)}
            disabled={disabled}
            onChange={(e) => {
              try {
                const parsed = JSON.parse(e.target.value);
                update({ config: typeof parsed === 'object' && parsed !== null ? parsed as Record<string, unknown> : {} });
              } catch {
                // Invalid JSON during typing — let the user finish editing.
                // We swallow the parse error here; on submit, schema validation
                // will reject if the config never becomes valid JSON.
              }
            }}
            style={{ width: '100%', fontFamily: 'var(--font-mono)', fontSize: 12 }}
          />
        </FieldRow>
      )}
    </div>
  );
}

// ---- Shared building blocks (mirrored from SkillDefinitionEditor) ---------

interface ToggleableCardProps {
  title: string;
  enabled: boolean;
  disabled?: boolean;
  onToggle: (on: boolean) => void;
  helpOff: string;
  helpOn: string;
  children?: React.ReactNode;
}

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


function TagsInput({
  tags, disabled, onChange,
}: { tags: string[]; disabled?: boolean; onChange: (next: string[]) => void }) {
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

function coerce(input: unknown): ItemDefinitionData {
  const def = defaultItemData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<ItemDefinitionData>;

  return {
    displayName: typeof v.displayName === 'string' ? v.displayName : def.displayName,
    description: typeof v.description === 'string' ? v.description : undefined,
    category: ITEM_CATEGORIES.some((c) => c.key === v.category)
      ? (v.category as ItemCategory)
      : def.category,
    iconRef: typeof v.iconRef === 'string' ? v.iconRef : undefined,
    modelRef: { ...(def.modelRef ?? {}), ...(v.modelRef ?? {}) },
    stackable: typeof v.stackable === 'boolean' ? v.stackable : false,
    maxStack: typeof v.maxStack === 'number' ? v.maxStack : 1,
    rarity: ITEM_RARITIES.some((r) => r.key === v.rarity)
      ? (v.rarity as ItemRarity)
      : def.rarity,
    value: typeof v.value === 'number' ? v.value : 0,
    statBonuses: dropPlaceholderKeys(v.statBonuses),
    useEffect: coerceUseEffect(v.useEffect),
    armorTypeId: typeof v.armorTypeId === 'string' && v.armorTypeId ? v.armorTypeId : undefined,
    tags: Array.isArray(v.tags) ? v.tags.filter((s): s is string => typeof s === 'string') : [],
  };
}

function coerceUseEffect(input: unknown): UseEffect | undefined {
  if (typeof input !== 'object' || input === null) return undefined;
  const v = input as Partial<UseEffect>;
  // Preserve sub-object even if kind is bogus — the editor will show a
  // sensible default. But if both fields are missing, drop entirely.
  if (v.kind === undefined && v.config === undefined) return undefined;
  return {
    kind: USE_EFFECT_KINDS.some((k) => k.key === v.kind) ? (v.kind as UseEffectKind) : undefined,
    config: typeof v.config === 'object' && v.config !== null ? (v.config as Record<string, unknown>) : {},
  };
}
