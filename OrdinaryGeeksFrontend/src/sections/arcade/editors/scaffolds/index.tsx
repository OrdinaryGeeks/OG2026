import type { EditorProps } from '../registry';
import { ScaffoldEditor } from './ScaffoldEditor';

/**
 * Factory that produces a scaffold component for a given kind.
 * Keeps each scaffold tiny while making swap-in trivial: when
 * a real editor is built, replace the registry entry — no other change.
 */
function scaffold(kindLabel: string, futureDescription: string) {
  const Component = (props: EditorProps<unknown>) => (
    <ScaffoldEditor kindLabel={kindLabel} futureDescription={futureDescription} {...props} />
  );
  Component.displayName = `${kindLabel.replace(/\s+/g, '')}Scaffold`;
  return Component;
}

// One scaffold per non-flagship kind. The "future" sentence is honest about
// what specialization would actually buy us — not vague aspirations.

export const ArmorTypeScaffold = scaffold(
  'Armor Type',
  'A specialized editor would offer a damage-mitigation matrix UI cross-referenced against DamageType envelopes.',
);

export const DamageTypeScaffold = scaffold(
  'Damage Type',
  'A specialized editor would visualize the resistance matrix across all armor types.',
);

export const DescriptionTemplateScaffold = scaffold(
  'Description Template',
  'A specialized editor would let you preview the template against a sample entity.',
);

export const PointOfInterestScaffold = scaffold(
  'Point of Interest',
  'A specialized editor would let you place a POI on a Map envelope and preview its trigger radius.',
);

export const RandomRangeDefinitionScaffold = scaffold(
  'Random Range',
  'A specialized editor would offer a histogram preview of the distribution.',
);

export const StatDefinitionScaffold = scaffold(
  'Stat Definition',
  'A specialized editor would visualize derived-stat dependencies as a DAG.',
);

export const GameManifestScaffold = scaffold(
  'Game Manifest',
  'A specialized editor would group manifest fields into Identity / Modes / Files tabs and preview the asset bundle.',
);
