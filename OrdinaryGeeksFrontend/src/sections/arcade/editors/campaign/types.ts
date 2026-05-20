/**
 * Mirror of contracts/kinds/CampaignDefinition.schema.json.
 */

export type TriggerKind =
  | 'questCompleted'
  | 'eventFired'
  | 'mapEntered'
  | 'playerLevel'
  | 'custom';

export interface TriggerCondition {
  kind?: TriggerKind;
  /** Quest id, event key, map id, level number (as string), or custom predicate. */
  value?: string;
}

export interface PerWorldMessage {
  worldKey: string;
  message: string;
}

export interface Chapter {
  id: string;
  title?: string;
  narrativeText: string;
  triggerCondition?: TriggerCondition;
  mapId?: string | null;
  scalingRubricId?: string | null;
  perWorldMessages?: PerWorldMessage[];
  perPlayerInCoop?: boolean;
}

export interface CampaignData {
  name?: string;
  description?: string;
  chapters: Chapter[];
}

export const TRIGGER_KINDS: TriggerKind[] = [
  'questCompleted', 'eventFired', 'mapEntered', 'playerLevel', 'custom',
];

/**
 * The `value` field's meaning depends on `kind`. Surface as a placeholder
 * so authors don't have to memorize.
 */
export const TRIGGER_VALUE_HINTS: Record<TriggerKind, string> = {
  questCompleted: 'Quest id (e.g. "rat-trouble")',
  eventFired:     'Event key (e.g. "tutorial.completed")',
  mapEntered:     'Map id (e.g. "dungeon-1")',
  playerLevel:    'Level number (e.g. "5")',
  custom:         'Custom predicate string',
};

/** A nicer label than the enum value itself. */
export const TRIGGER_KIND_LABELS: Record<TriggerKind, string> = {
  questCompleted: 'Quest completed',
  eventFired:     'Event fired',
  mapEntered:     'Map entered',
  playerLevel:    'Player level',
  custom:         'Custom',
};
