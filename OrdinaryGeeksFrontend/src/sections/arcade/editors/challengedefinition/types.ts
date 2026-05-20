/**
 * Mirror of contracts/kinds/ChallengeDefinition.schema.json.
 *
 * Cross-game challenge — the envelope's gameId is null and `scope` lists
 * which games count. Steps share the quest-step shape but are evaluated
 * server-side.
 */

export type StepType = 'eventCount' | 'eventOnce' | 'stat' | 'custom';

export interface ChallengeStep {
  id: string;
  type: StepType;
  eventKey?: string;
  count?: number;
  description?: string;
  /** Free-form JSON predicate evaluated server-side. */
  predicate?: Record<string, unknown>;
}

export interface ChallengeDefinitionData {
  /** Game slugs that count toward this challenge. ['*'] means all games. */
  scope: string[];
  description?: string;
  steps: ChallengeStep[];
  rewardBonusIds?: string[];
  rewardXp?: number;
  /** UTC ISO datetime, or null for perpetual. */
  expiresAt?: string | null;
}

export const STEP_TYPES: ReadonlyArray<{ key: StepType; label: string; help: string }> = [
  { key: 'eventCount', label: 'Event count',  help: 'Fires N times. Uses eventKey + count.' },
  { key: 'eventOnce',  label: 'Event once',   help: 'Fires once. Uses eventKey.' },
  { key: 'stat',       label: 'Stat predicate', help: 'A stat reaches a value. Uses predicate.' },
  { key: 'custom',     label: 'Custom',       help: 'Free-form server-evaluated predicate.' },
];

/** Which fields are meaningful for each step type. */
export const STEP_FIELDS: Record<StepType, ReadonlyArray<keyof ChallengeStep>> = {
  eventCount: ['eventKey', 'count'],
  eventOnce:  ['eventKey'],
  stat:       ['predicate'],
  custom:     ['predicate'],
};

export function defaultChallengeData(): ChallengeDefinitionData {
  return {
    scope: ['*'],
    steps: [],
    rewardBonusIds: [],
    rewardXp: 0,
    expiresAt: null,
  };
}

export function defaultStep(): ChallengeStep {
  return { id: '', type: 'eventCount', eventKey: '', count: 1 };
}
