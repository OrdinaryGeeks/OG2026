import type { Envelope, KindName } from '@arcade/types/api';

export interface StarterPack {
  id: string;
  label: string;
  description: string;
  /** Hint shown after a seed run summarising what landed. */
  summary: string;
  /**
   * Builder is a function (not a static list) so the gameSlug is woven into
   * every envelope at creation time without a separate post-processing pass.
   * The envelopes are POSTed in array order — kinds that other kinds reference
   * (ArmorType, DamageType, StatDefinition) must come before their dependents.
   */
  build(gameSlug: string): Array<Envelope<unknown>>;
}

function env<TData>(
  gameSlug: string,
  kind: KindName,
  id: string,
  name: string,
  data: TData,
): Envelope<TData> {
  return {
    $schema: 'arcadeforge.v1',
    kind,
    id,
    name,
    version: 1,
    gameId: gameSlug,
    data,
  };
}

const RPG_BASICS: StarterPack = {
  id: 'rpg-basics',
  label: 'RPG Basics',
  description:
    'Five core stats, two damage types, two armor types, a keyboard input profile, a linear level curve to 30, and an HP/MP HUD. Enough to spin up a hero, hit a slime, and not look at empty editors.',
  summary:
    '5 StatDefinitions · 2 DamageTypes · 2 ArmorTypes · 1 InputProfile · 1 LevelCurve · 1 HudDefinition',
  build(gameSlug) {
    const stat = (id: string, displayName: string, abbreviation: string,
      max: number, isResource: boolean, color: string) =>
      env(gameSlug, 'StatDefinition', id, displayName, {
        displayName,
        abbreviation,
        min: 0,
        max,
        default: max,
        regenPerSec: isResource ? 1 : 0,
        isResource,
        uiColor: color,
      });

    const damageType = (id: string, displayName: string, color: string,
      matrix: Record<string, number>) =>
      env(gameSlug, 'DamageType', id, displayName, {
        displayName,
        uiColor: color,
        matrix,
      });

    const armorType = (id: string, displayName: string, description: string) =>
      env(gameSlug, 'ArmorType', id, displayName, { displayName, description });

    return [
      stat('hp', 'Health', 'HP', 100, false, '#E53935'),
      stat('mp', 'Mana', 'MP', 50, true, '#1E88E5'),
      stat('atk', 'Attack', 'ATK', 100, false, '#F4511E'),
      stat('def', 'Defense', 'DEF', 100, false, '#6D4C41'),
      stat('spd', 'Speed', 'SPD', 100, false, '#43A047'),

      armorType('light', 'Light Armor', 'Cloth, leather, robes. Cheap mobility, fragile.'),
      armorType('heavy', 'Heavy Armor', 'Plate, chain. Strong against physical, slows movement.'),

      // Physical is strong vs light, weak vs heavy. Magical inverts.
      damageType('physical', 'Physical', '#9E9E9E', { light: 1.25, heavy: 0.75 }),
      damageType('magical', 'Magical', '#8E24AA', { light: 0.75, heavy: 1.25 }),

      env(gameSlug, 'InputProfile', 'keyboard-default', 'Keyboard (default)', {
        deviceKind: 'keyboardMouse',
        actionMap: 'Player',
        bindings: [
          {
            action: 'Move',
            path: '2DVector',
            isComposite: true,
            compositeName: '2DVector',
            compositeParts: [
              { name: 'up', path: '<Keyboard>/w' },
              { name: 'down', path: '<Keyboard>/s' },
              { name: 'left', path: '<Keyboard>/a' },
              { name: 'right', path: '<Keyboard>/d' },
            ],
            groups: 'Keyboard&Mouse',
          },
          { action: 'Jump', path: '<Keyboard>/space', groups: 'Keyboard&Mouse' },
          { action: 'Interact', path: '<Keyboard>/e', groups: 'Keyboard&Mouse' },
          { action: 'Sprint', path: '<Keyboard>/leftShift', groups: 'Keyboard&Mouse' },
          { action: 'AttackPrimary', path: '<Mouse>/leftButton', groups: 'Keyboard&Mouse' },
          { action: 'AttackSecondary', path: '<Mouse>/rightButton', groups: 'Keyboard&Mouse' },
          { action: 'Skill1', path: '<Keyboard>/1', groups: 'Keyboard&Mouse' },
          { action: 'Skill2', path: '<Keyboard>/2', groups: 'Keyboard&Mouse' },
          { action: 'Skill3', path: '<Keyboard>/3', groups: 'Keyboard&Mouse' },
          { action: 'Skill4', path: '<Keyboard>/4', groups: 'Keyboard&Mouse' },
        ],
      }),

      env(gameSlug, 'LevelCurve', 'default', 'Default XP curve', {
        maxLevel: 30,
        // Linear 100xp/level. Replace with a power curve in the editor when
        // pacing starts to matter; the keyframes UI handles tangents.
        keyframes: Array.from({ length: 30 }, (_, i) => ({
          time: i + 1,
          value: i * 100,
          inTangent: 0,
          outTangent: 0,
        })),
      }),

      env(gameSlug, 'HudDefinition', 'default', 'Default HUD', {
        canvasResolution: { width: 1920, height: 1080 },
        widgets: [
          {
            widgetKind: 'Health',
            anchor: 'topLeft',
            offset: { x: 24, y: 24 },
            size: { width: 240, height: 28 },
            configJson: { statId: 'hp' },
          },
          {
            widgetKind: 'Resource',
            anchor: 'topLeft',
            offset: { x: 24, y: 60 },
            size: { width: 240, height: 18 },
            configJson: { statId: 'mp' },
          },
          {
            widgetKind: 'Hotbar',
            anchor: 'bottomCenter',
            offset: { x: 0, y: -32 },
            size: { width: 480, height: 64 },
            configJson: { slotCount: 4 },
          },
        ],
      }),
    ];
  },
};

export const STARTER_PACKS: StarterPack[] = [RPG_BASICS];

export function findStarterPack(id: string | null): StarterPack | null {
  if (!id) return null;
  return STARTER_PACKS.find((p) => p.id === id) ?? null;
}
