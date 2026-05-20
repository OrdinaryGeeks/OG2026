/**
 * Mirror of contracts/kinds/ClassDefinition.schema.json.
 *
 * Player or NPC class. Defines base stats (statId → starting value), per-level
 * stat deltas (same shape), and a list of skills granted at specific levels.
 */

export interface GrantedSkill {
  /** Logical envelopeId of a SkillDefinition. */
  skillId: string;
  /** Player level at which the skill becomes available (1-indexed). */
  atLevel: number;
}

export interface ClassDefinitionData {
  displayName: string;
  description?: string;
  /** Map of statId → starting value. */
  baseStats: Record<string, number>;
  /** Map of statId → amount added per level-up. */
  perLevelDelta?: Record<string, number>;
  grantedSkills?: GrantedSkill[];
  iconRef?: string;
}

export function defaultClassData(): ClassDefinitionData {
  return {
    displayName: '',
    baseStats: {},
    perLevelDelta: {},
    grantedSkills: [],
  };
}
