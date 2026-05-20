import { describe, expect, it } from 'vitest';
import { screen, fireEvent } from '@testing-library/react';
import { renderEditor } from '@arcade/test/renderEditor';
import { ScalingRubricEditor } from './ScalingRubricEditor';
import { defaultRubricData } from './types';

/**
 * Tests for ScalingRubric specialty editor.
 *
 * <p>The editor's user-visible contract:</p>
 * <ul>
 *   <li>Empty / unknown input coerces to a valid 3-curve rubric.</li>
 *   <li>Tab strip switches the active curve without losing the others' state.</li>
 *   <li>combineMode dropdown round-trips through onChange.</li>
 *   <li>The "applies to" checkboxes toggle independently and write back.</li>
 * </ul>
 *
 * <p>The chart's drag interactions are NOT tested directly — RTL's
 * fireEvent for SVG mouse coords is finicky. We rely on the keyframe
 * table for deterministic edit assertions.</p>
 *
 * <p>Selector style: this file mixes label-bound queries (where the
 * a11y migration has reached) and direct queries (where it hasn't, e.g.
 * the appliesTo checkboxes which are inside wrapping labels). Both
 * styles are valid; label-bound is preferred when available because it
 * also serves as an a11y assertion.</p>
 */
describe('ScalingRubricEditor', () => {
  it('coerces empty input into a valid default rubric on first edit', () => {
    const { getValue } = renderEditor(ScalingRubricEditor, {
      initialValue: undefined,
    });

    const combineSelect = screen.getByLabelText('Combine mode');
    fireEvent.change(combineSelect, { target: { value: 'add' } });

    const v = getValue() as ReturnType<typeof defaultRubricData>;
    expect(v.combineMode).toBe('add');
    expect(v.byGameTime.keyframes.length).toBeGreaterThanOrEqual(2);
    expect(v.byPlayerLevel.keyframes.length).toBeGreaterThanOrEqual(2);
    expect(v.byZoneLevel.keyframes.length).toBeGreaterThanOrEqual(2);
  });

  it('switches active curve via tab strip without losing other curves', () => {
    const { getValue } = renderEditor(ScalingRubricEditor, {
      initialValue: defaultRubricData(),
    });

    fireEvent.click(screen.getByRole('button', { name: /by player level/i }));

    // The Add-keyframe button now appends to playerLevel.
    fireEvent.click(screen.getByRole('button', { name: /add keyframe/i }));

    const v = getValue() as ReturnType<typeof defaultRubricData>;
    expect(v.byPlayerLevel.keyframes.length).toBe(3);
    expect(v.byGameTime.keyframes.length).toBe(2);
    expect(v.byZoneLevel.keyframes.length).toBe(2);
  });

  it('toggles appliesTo checkboxes independently', () => {
    const { getValue } = renderEditor(ScalingRubricEditor, {
      initialValue: defaultRubricData(),
    });

    // The four checkboxes are in a row — find by label text adjacent.
    const lootTierLabel = screen.getByText(/loot tier/i).closest('label');
    expect(lootTierLabel).not.toBeNull();
    const lootTierCheckbox = lootTierLabel!.querySelector('input[type=checkbox]') as HTMLInputElement;
    expect(lootTierCheckbox).toBeChecked();
    fireEvent.click(lootTierCheckbox);

    const v = getValue() as ReturnType<typeof defaultRubricData>;
    expect(v.appliesTo?.lootTier).toBe(false);
    expect(v.appliesTo?.enemyHp).toBe(true);
  });
});
