import type { ComponentType } from 'react';
import type { KindName } from '@arcade/types/api';
import { GenericEditor } from './generic/GenericEditor';
import { MapEditor } from './map/MapEditor';
import { DialogueEditor } from './dialogue/DialogueEditor';
import { LootEditor } from './loot/LootEditor';
import { LevelCurveEditor } from './levelcurve/LevelCurveEditor';
import { InputProfileEditor } from './inputprofile/InputProfileEditor';
import { QuestEditor } from './quest/QuestEditor';
import { CampaignEditor } from './campaign/CampaignEditor';
import { HudEditor } from './hud/HudEditor';
import { ScalingRubricEditor } from './scalingrubric/ScalingRubricEditor';
import { EntityDefinitionEditor } from './entitydefinition/EntityDefinitionEditor';
import { SkillDefinitionEditor } from './skilldefinition/SkillDefinitionEditor';
import { ItemDefinitionEditor } from './itemdefinition/ItemDefinitionEditor';
import { ClassDefinitionEditor } from './classdefinition/ClassDefinitionEditor';
import { ChallengeDefinitionEditor } from './challengedefinition/ChallengeDefinitionEditor';
import { BonusDefinitionEditor } from './bonusdefinition/BonusDefinitionEditor';
import { BuildingDefinitionEditor } from './buildingdefinition/BuildingDefinitionEditor';
import { PlacementDefinitionEditor } from './placementdefinition/PlacementDefinitionEditor';
import {
  ArmorTypeScaffold,
  DamageTypeScaffold,
  DescriptionTemplateScaffold,
  GameManifestScaffold,
  PointOfInterestScaffold,
  RandomRangeDefinitionScaffold,
  StatDefinitionScaffold,
} from './scaffolds';

/**
 * Props every editor must accept. The editor owns the form state and
 * reports back to the parent via `onChange`. Validation lives at the
 * envelope level (handled by the page).
 */
export interface EditorProps<TData = unknown> {
  /** The compiled JSON Schema for the envelope's `data` field. */
  schema: object;
  /** Current data value (the envelope's `data` field). */
  value: TData;
  onChange: (next: TData) => void;
  /** Read-only mode (e.g., during save). */
  disabled?: boolean;
  /**
   * Slug of the game this envelope belongs to, or undefined for cross-game
   * envelopes. Editors that need to resolve sibling envelopes (e.g. an
   * itemRef picker that lists ItemDefinitions in the same game) use this.
   * Editors that don't reference siblings can ignore it.
   */
  gameSlug?: string;
  /**
   * Logical envelopeId of the envelope being edited, when known. Editors that
   * pick OTHER envelopes of the same kind (e.g. SkillDefinition's
   * `prerequisites` field, which is a list of other skills) use this to
   * exclude the current envelope from its own picker. Undefined while
   * creating a new envelope.
   */
  envelopeId?: string;
}

type EditorComponent = ComponentType<EditorProps<unknown>>;

/**
 * Real specialty editors for kinds that genuinely benefit from a custom UI.
 * Anything not listed here goes through the scaffold below — which is
 * itself a thin wrapper around GenericEditor (RJSF + custom widgets).
 *
 * The split exists so reviewers can tell at a glance which kinds have
 * received specialized attention vs. which use the generic form.
 */
const SPECIALTY: Partial<Record<KindName, EditorComponent>> = {
  MapDefinition: MapEditor as EditorComponent,
  DialogueTree: DialogueEditor as EditorComponent,
  LootTable: LootEditor as EditorComponent,
  LevelCurve: LevelCurveEditor as EditorComponent,
  InputProfile: InputProfileEditor as EditorComponent,
  QuestDefinition: QuestEditor as EditorComponent,
  CampaignDefinition: CampaignEditor as EditorComponent,
  HudDefinition: HudEditor as EditorComponent,
  ScalingRubric: ScalingRubricEditor as EditorComponent,
  EntityDefinition: EntityDefinitionEditor as EditorComponent,
  SkillDefinition: SkillDefinitionEditor as EditorComponent,
  ItemDefinition: ItemDefinitionEditor as EditorComponent,
  ClassDefinition: ClassDefinitionEditor as EditorComponent,
  ChallengeDefinition: ChallengeDefinitionEditor as EditorComponent,
  BonusDefinition: BonusDefinitionEditor as EditorComponent,
  BuildingDefinition: BuildingDefinitionEditor as EditorComponent,
  PlacementDefinition: PlacementDefinitionEditor as EditorComponent,
};

/**
 * Scaffold registrations. Every kind that doesn't have a real specialty
 * editor still gets a registry entry, so:
 *  - The list of editable kinds is explicit.
 *  - Adding a real editor later is a one-line swap in SPECIALTY above.
 *  - Reviewers see "Scaffold" in the page header instead of a silent
 *    generic-by-default fallthrough that hides intent.
 */
const SCAFFOLDS: Partial<Record<KindName, EditorComponent>> = {
  ArmorType: ArmorTypeScaffold as EditorComponent,
  DamageType: DamageTypeScaffold as EditorComponent,
  DescriptionTemplate: DescriptionTemplateScaffold as EditorComponent,
  GameManifest: GameManifestScaffold as EditorComponent,
  PointOfInterest: PointOfInterestScaffold as EditorComponent,
  RandomRangeDefinition: RandomRangeDefinitionScaffold as EditorComponent,
  StatDefinition: StatDefinitionScaffold as EditorComponent,
};

export type EditorKindLabel = 'specialty' | 'scaffold' | 'generic';

export function pickEditor(kind: KindName): EditorComponent {
  return SPECIALTY[kind] ?? SCAFFOLDS[kind] ?? (GenericEditor as EditorComponent);
}

export function editorKind(kind: KindName): EditorKindLabel {
  if (kind in SPECIALTY) return 'specialty';
  if (kind in SCAFFOLDS) return 'scaffold';
  return 'generic';
}

/** Helpful for the UI to show a label on the edit page. */
export function hasSpecialtyEditor(kind: KindName): boolean {
  return kind in SPECIALTY;
}
