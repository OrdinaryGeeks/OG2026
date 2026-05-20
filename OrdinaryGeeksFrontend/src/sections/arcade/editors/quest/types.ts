/**
 * Mirror of contracts/kinds/QuestDefinition.schema.json. Local copy — same
 * pattern as the Loot and Dialogue editors.
 */

export type QuestStepType =
  | 'talkTo'
  | 'kill'
  | 'reach'
  | 'collect'
  | 'useSkill'
  | 'custom';

export interface QuestStep {
  id: string;
  type: QuestStepType;
  /** Entity / item / location / skill id depending on `type`. */
  targetId?: string;
  count?: number;
  description?: string;
  /** Successor step ids. Empty = terminal step, triggers rewards. */
  nextStepIds?: string[];
  /** When type='custom', the EventBus key that completes this step. */
  customEventKey?: string;
}

export interface QuestData {
  name: string;
  description?: string;
  prereqQuestIds?: string[];
  steps: QuestStep[];
  rewardLootTableId?: string | null;
  rewardXp?: number;
  rewardBonusIds?: string[];
  rewardUnlocksQuestIds?: string[];
  isRepeatable?: boolean;
  tags?: string[];
}

export const STEP_TYPES: QuestStepType[] = [
  'talkTo', 'kill', 'reach', 'collect', 'useSkill', 'custom',
];

/**
 * Friendly help for the targetId field — its meaning depends on the step type.
 * Surfaced as a placeholder in the inspector so authors don't have to remember.
 */
export const TARGET_HINTS: Record<QuestStepType, string> = {
  talkTo: 'Entity id (NPC)',
  kill: 'Entity id (enemy)',
  reach: 'Location / POI id',
  collect: 'Item id',
  useSkill: 'Skill id',
  custom: '(unused — use customEventKey)',
};

/** Layout map persisted to localStorage; not part of the schema. */
export interface QuestLayout {
  [stepId: string]: { x: number; y: number };
}
