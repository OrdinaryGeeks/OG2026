// Wire-format types for the GrillCook section. Field names + casing must match
// OrdinaryGeeks.GrillCook.Models.Dtos on the backend.

export const COOKING_METHODS = [
  'grill',
  'oven',
  'stove',
  'pot',
  'slow-cooker',
  'pressure-cooker',
  'air-fryer',
  'smoker',
  'sous-vide',
  'microwave',
  'other',
] as const;
export type CookingMethod = typeof COOKING_METHODS[number];

export const METHOD_LABELS: Record<CookingMethod, string> = {
  grill:             'Grill',
  oven:              'Oven',
  stove:             'Stovetop',
  pot:               'Pot / boiling',
  'slow-cooker':     'Slow cooker',
  'pressure-cooker': 'Pressure cooker',
  'air-fryer':       'Air fryer',
  smoker:            'Smoker',
  'sous-vide':       'Sous vide',
  microwave:         'Microwave',
  other:             'Other',
};

export type KnowledgeSource = 'system' | 'user';

export interface KnowledgeEntry {
  id:              string;
  food:            string;
  cut:             string | null;
  method:          CookingMethod;
  tempF:           number | null;
  timeMinutes:     number | null;
  timeUnit:        string | null;
  internalTargetF: number | null;
  notes:           string | null;
  source:          KnowledgeSource;
  createdAt:       string;     // ISO
  updatedAt:       string;     // ISO
}

export interface CreateKnowledgeRequest {
  food:            string;
  cut?:            string | null;
  method:          CookingMethod;
  tempF?:          number | null;
  timeMinutes?:    number | null;
  timeUnit?:       string | null;
  internalTargetF?: number | null;
  notes?:          string | null;
}

export type UpdateKnowledgeRequest = CreateKnowledgeRequest;

// ── Cook sessions ──

export interface CookSession {
  id:                string;
  knowledgeEntryId:  string | null;
  food:              string;
  cut:               string | null;
  method:            CookingMethod;
  targetTimeMinutes: number | null;
  targetTempF:       number | null;
  targetInternalF:   number | null;
  actualTimeMinutes: number | null;
  actualTempF:       number | null;
  actualInternalF:   number | null;
  notes:             string | null;
  startedAt:         string;
  endedAt:           string | null;
}

export interface StartCookSessionRequest {
  knowledgeEntryId?:  string | null;
  food:               string;
  cut?:               string | null;
  method:             CookingMethod;
  targetTimeMinutes?: number | null;
  targetTempF?:       number | null;
  targetInternalF?:   number | null;
  notes?:             string | null;
  startedAtUtc?:      string;
}

export interface UpdateCookSessionRequest {
  food?:              string;
  cut?:               string | null;
  method?:            CookingMethod;
  targetTimeMinutes?: number | null;
  targetTempF?:       number | null;
  targetInternalF?:   number | null;
  actualTimeMinutes?: number | null;
  actualTempF?:       number | null;
  actualInternalF?:   number | null;
  notes?:             string | null;
}

export interface EndCookSessionRequest {
  actualTimeMinutes?: number | null;
  actualTempF?:       number | null;
  actualInternalF?:   number | null;
  notes?:             string | null;
  endedAtUtc?:        string;
}
