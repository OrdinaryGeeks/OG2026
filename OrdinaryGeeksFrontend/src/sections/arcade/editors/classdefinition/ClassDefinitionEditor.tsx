import { useMemo } from 'react';
import type { EditorProps } from '../registry';
import { EnvelopePicker } from '@arcade/components/refpicker/EnvelopePicker';
import { StatMapEditor, dropPlaceholderKeys } from '@arcade/components/refpicker/StatMapEditor';
import { FieldRow } from '@arcade/components/forms/FieldRow';
import { useFieldIds } from '@arcade/components/forms/useFieldIds';
import { SkillTreeView } from './SkillTreeView';
import { useSkillSummaries } from './useSkillSummaries';
import {
  defaultClassData,
  type ClassDefinitionData,
  type GrantedSkill,
} from './types';

/**
 * Specialty editor for ClassDefinition.
 *
 * What the custom UI buys over RJSF:
 *   - **`baseStats` and `perLevelDelta`** are `Record<statId, number>`. Both
 *     get a `StatMapEditor` so authors pick stats from a real list of
 *     StatDefinition envelopes — no fat-fingered ids.
 *   - **`grantedSkills`** is an ordered list of `{skillId, atLevel}`. Each
 *     row gets a SkillDefinition picker + level input.
 *   - **Skill Tree view** renders prerequisite edges (read from each
 *     granted skill's <code>SkillDefinition.prerequisites</code>) so authors
 *     can see at a glance whether the class's progression is reachable.
 *     Missing prerequisites (referenced but not granted) appear above the
 *     tree in a dashed-warning row to surface authoring oversights.
 */
export function ClassDefinitionEditor({ value, onChange, disabled, gameSlug }: EditorProps<unknown>) {
  const data: ClassDefinitionData = useMemo(() => coerce(value), [value]);

  const update = (patch: Partial<ClassDefinitionData>) => onChange({ ...data, ...patch });

  const skills = data.grantedSkills ?? [];
  const updateSkills = (next: GrantedSkill[]) => update({ grantedSkills: next });

  const addSkill = () => updateSkills([...skills, { skillId: '', atLevel: 1 }]);
  const removeSkill = (i: number) => updateSkills(skills.filter((_, idx) => idx !== i));
  const setSkill = (i: number, patch: Partial<GrantedSkill>) => {
    const next = [...skills];
    next[i] = { ...next[i]!, ...patch };
    updateSkills(next);
  };

  // Fetch summaries (display name + prerequisites) for each granted skill so
  // the Skill Tree below can render labels and prerequisite edges. Cached
  // per-skill via useQueries; rerenders that drop a skill don't refetch the
  // others.
  const summaries = useSkillSummaries(gameSlug, skills.map((s) => s.skillId));

  const fieldId = useFieldIds();

  return (
    <div className="col" style={{ gap: 16 }}>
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
      </div>

      {/* ----- Base stats ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Base stats</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          Starting values for a level-1 character of this class.
        </span>
        <StatMapEditor
          value={data.baseStats}
          disabled={disabled}
          gameSlug={gameSlug}
          onChange={(next) => update({ baseStats: next })}
          emptyHint="(no base stats)"
          addLabel="+ Add stat"
        />
      </div>

      {/* ----- Per-level deltas ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Per-level deltas</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          Amount added to each stat on every level-up. Final stat at level N
          = baseStat + (N − 1) × perLevelDelta.
        </span>
        <StatMapEditor
          value={data.perLevelDelta ?? {}}
          disabled={disabled}
          gameSlug={gameSlug}
          onChange={(next) => update({ perLevelDelta: next })}
          emptyHint="(flat — no growth per level)"
          addLabel="+ Add delta"
          numericStep={0.5}
        />
      </div>

      {/* ----- Granted skills ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Granted skills</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          Skills the class learns at specific levels. Empty = no class-granted
          skills (they may still be learnable through other paths).
        </span>

        {skills.length === 0 && (
          <span className="muted" style={{ fontSize: 12 }}>(none)</span>
        )}
        {skills.map((g, i) => {
          // Exclude already-picked skills from sibling rows so the same skill
          // can't be granted twice. The current row's value stays pickable
          // in its own dropdown.
          const exclude = new Set(
            skills.filter((_, j) => j !== i && skills[j]!.skillId).map((s) => s.skillId),
          );
          return (
            <div key={i} className="row" style={{ gap: 8, alignItems: 'center' }}>
              <div style={{ flex: '1 1 240px' }}>
                {gameSlug ? (
                  <EnvelopePicker
                    gameSlug={gameSlug}
                    kind="SkillDefinition"
                    value={g.skillId || null}
                    disabled={disabled}
                    exclude={exclude}
                    onChange={(next) => setSkill(i, { skillId: next ?? '' })}
                    placeholder="-- pick a skill --"
                  />
                ) : (
                  <input
                    type="text"
                    value={g.skillId}
                    disabled={disabled}
                    onChange={(e) => setSkill(i, { skillId: e.target.value })}
                    style={{ width: '100%' }}
                  />
                )}
              </div>
              <label className="row" style={{ gap: 4, alignItems: 'center', fontSize: 12 }}>
                at level
                <input
                  type="number"
                  min={1}
                  step={1}
                  value={g.atLevel}
                  disabled={disabled}
                  onChange={(e) => {
                    const v = Number.parseInt(e.target.value, 10);
                    setSkill(i, { atLevel: Number.isFinite(v) && v >= 1 ? v : 1 });
                  }}
                  style={{ width: 80 }}
                />
              </label>
              <button type="button" disabled={disabled} onClick={() => removeSkill(i)} aria-label={`Remove granted skill ${i + 1}`}>×</button>
            </div>
          );
        })}
        <button type="button" disabled={disabled} onClick={addSkill} style={{ alignSelf: 'flex-start' }}>
          + Grant a skill
        </button>
      </div>

      {/* ----- Skill tree visualization (read-only) ----- */}
      <div className="card col" style={{ gap: 12 }}>
        <h3 style={{ margin: 0, fontSize: 14 }}>Skill tree</h3>
        <span className="muted" style={{ fontSize: 11 }}>
          Read-only graph of the granted skills, grouped by <code>atLevel</code>
          (low at top → high at bottom). Edges come from each skill's
          <code> prerequisites</code> field on its SkillDefinition. Skills
          referenced as prerequisites but not in the granted list appear in
          the warning row above with a dashed outline — typical signal of an
          authoring oversight (the class progression has a gap).
          {' '}Edit prerequisites in the SkillDefinition editor.
        </span>
        <SkillTreeView
          grantedSkills={skills}
          summariesById={summaries.byId}
          loading={summaries.loading}
          hasError={summaries.hasError}
        />
      </div>
    </div>
  );
}

// ---- coercion ----

function coerce(input: unknown): ClassDefinitionData {
  const def = defaultClassData();
  if (typeof input !== 'object' || input === null) return def;
  const v = input as Partial<ClassDefinitionData>;

  const grantedSkills: GrantedSkill[] = Array.isArray(v.grantedSkills)
    ? v.grantedSkills
        .filter((g): g is GrantedSkill =>
          typeof g === 'object' && g !== null
          && typeof (g as GrantedSkill).skillId === 'string'
          && typeof (g as GrantedSkill).atLevel === 'number')
        .map((g) => ({
          skillId: g.skillId,
          atLevel: Math.max(1, Math.round(g.atLevel)),
        }))
    : [];

  return {
    displayName: typeof v.displayName === 'string' ? v.displayName : def.displayName,
    description: typeof v.description === 'string' ? v.description : undefined,
    baseStats: dropPlaceholderKeys(v.baseStats),
    perLevelDelta: dropPlaceholderKeys(v.perLevelDelta),
    grantedSkills,
    iconRef: typeof v.iconRef === 'string' ? v.iconRef : undefined,
  };
}
