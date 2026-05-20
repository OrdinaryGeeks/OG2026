/**
 * Mirror of contracts/kinds/InputProfile.schema.json. Local copy so the editor
 * doesn't depend on a generated types file — same convention as the loot editor.
 */

export type DeviceKind =
  | 'keyboard'
  | 'keyboardMouse'
  | 'mouseOnly'
  | 'gamepadXbox'
  | 'gamepadPS'
  | 'gamepadGeneric';

export type ActionMap = 'Player' | 'UI';

export interface CompositePart {
  /** e.g. 'up', 'down', 'left', 'right'. */
  name: string;
  path: string;
}

export interface Binding {
  /** Action name as defined in ArcadeInputActions (e.g. 'Jump', 'AttackPrimary'). */
  action: string;
  /** Unity Input System path, e.g. '<Keyboard>/space' or '<Gamepad>/buttonSouth'. */
  path: string;
  groups?: string;
  isComposite?: boolean;
  compositeName?: string;
  compositeParts?: CompositePart[];
}

export interface InputProfileData {
  deviceKind: DeviceKind;
  actionMap?: ActionMap;
  bindings: Binding[];
}

export const DEVICE_KINDS: DeviceKind[] = [
  'keyboard',
  'keyboardMouse',
  'mouseOnly',
  'gamepadXbox',
  'gamepadPS',
  'gamepadGeneric',
];

export const ACTION_MAPS: ActionMap[] = ['Player', 'UI'];

/**
 * Friendly defaults: the action set ArcadeInputActions.inputactions will commonly
 * carry. Editors prepopulate suggestions from this list. Authors are NOT
 * restricted to it — the schema accepts any string for `action`.
 */
export const SUGGESTED_ACTIONS = [
  'Move',
  'Look',
  'Jump',
  'Interact',
  'OpenMap',
  'Sprint',
  'AttackPrimary',
  'AttackSecondary',
  'Skill1',
  'Skill2',
  'Skill3',
  'Skill4',
] as const;
