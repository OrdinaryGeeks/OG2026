import { describe, expect, it, vi, beforeEach } from 'vitest';
import { screen, fireEvent } from '@testing-library/react';
import { renderEditor } from '@arcade/test/renderEditor';
import { SkillDefinitionEditor } from './SkillDefinitionEditor';
import type { SkillDefinitionData } from './types';

// Mock the dataFilesApi so EnvelopePicker calls don't try to hit the network.
// The editor uses the picker for cost.statId and damage.damageTypeId.
vi.mock('@/api/endpoints', () => ({
  dataFilesApi: {
    list: vi.fn().mockResolvedValue({ items: [], total: 0 }),
  },
}));

describe('SkillDefinitionEditor', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('toggles the damage card on and off, instantiating defaults', () => {
    const { getValue } = renderEditor(SkillDefinitionEditor, {
      initialValue: {
        displayName: 'Fireball',
        cost: { statId: 'mana', amount: 25 },
        cooldown: 5,
      } as SkillDefinitionData,
      gameSlug: 'test',
    });

    // Find the Damage card's toggle. There are three ToggleableCards
    // (Damage, Shielding, PercentModifiers); the first is Damage.
    const checkboxes = screen.getAllByRole('checkbox');
    const damageToggle = checkboxes[0]!;
    expect(damageToggle).not.toBeChecked();

    fireEvent.click(damageToggle);
    let v = getValue() as SkillDefinitionData;
    expect(v.damage).toBeDefined();
    expect(v.damage?.shape).toBe('single');
    expect(v.damage?.amount).toBeGreaterThan(0);

    // Toggle back off — damage field is removed entirely.
    fireEvent.click(damageToggle);
    v = getValue() as SkillDefinitionData;
    expect(v.damage).toBeUndefined();
  });

  it('clears stale shape params when damage shape changes', () => {
    const { getValue } = renderEditor(SkillDefinitionEditor, {
      initialValue: {
        displayName: 'Fireball',
        cost: { statId: 'mana', amount: 25 },
        cooldown: 5,
        damage: {
          amount: 50,
          damageTypeId: 'fire',
          shape: 'linear',
          shapeParams: { length: 10, width: 2 },
        },
      } as SkillDefinitionData,
      gameSlug: 'test',
    });

    // The shape select is somewhere in the damage section. Find it by
    // option text — only the shape select has "Linear", "Area", "Splash".
    const shapeSelects = screen.getAllByRole('combobox');
    const shapeSelect = shapeSelects.find((sel) =>
      Array.from(sel.querySelectorAll('option')).some((o) => o.textContent === 'Splash'),
    );
    expect(shapeSelect).toBeDefined();
    fireEvent.change(shapeSelect!, { target: { value: 'area' } });

    const v = getValue() as SkillDefinitionData;
    expect(v.damage?.shape).toBe('area');
    // 'area' uses radius only — length/width should be cleared.
    expect(v.damage?.shapeParams?.radius).toBeDefined();
    expect(v.damage?.shapeParams?.length).toBeUndefined();
    expect(v.damage?.shapeParams?.width).toBeUndefined();
  });

  it('updates cooldown via the label-bound input', () => {
    const { getValue } = renderEditor(SkillDefinitionEditor, {
      initialValue: {
        displayName: 'Test',
        cost: { statId: 'mana', amount: 10 },
        cooldown: 5,
      } as SkillDefinitionData,
      gameSlug: 'test',
    });

    const cooldown = screen.getByLabelText('Cooldown (s)');
    expect((cooldown as HTMLInputElement).value).toBe('5');
    fireEvent.change(cooldown, { target: { value: '12' } });

    const v = getValue() as SkillDefinitionData;
    expect(v.cooldown).toBe(12);
  });

  it('toggles percentModifiers on and off, instantiating defaults', () => {
    const { getValue } = renderEditor(SkillDefinitionEditor, {
      initialValue: {
        displayName: 'Activate Holy',
        cost: { statId: 'constitution', amount: 5 },
        cooldown: 10,
      } as SkillDefinitionData,
      gameSlug: 'test',
    });

    // There are three ToggleableCards (Damage, Shielding, PercentModifiers).
    // The third checkbox is the PercentModifiers toggle.
    const checkboxes = screen.getAllByRole('checkbox');
    expect(checkboxes.length).toBeGreaterThanOrEqual(3);
    const pmToggle = checkboxes[2]!;
    expect(pmToggle).not.toBeChecked();

    fireEvent.click(pmToggle);
    let v = getValue() as SkillDefinitionData;
    expect(v.percentModifiers).toBeDefined();
    expect(v.percentModifiers?.incomingDamageReduction).toBe(0);
    expect(v.percentModifiers?.outgoingDamageMultiplier).toBe(1);
    expect(v.percentModifiers?.incomingHealMultiplier).toBe(1);
    expect(v.percentModifiers?.durationSec).toBe(5);

    // Toggle back off — field removed entirely.
    fireEvent.click(pmToggle);
    v = getValue() as SkillDefinitionData;
    expect(v.percentModifiers).toBeUndefined();
  });

  it('round-trips percentModifiers numeric inputs', () => {
    const { getValue } = renderEditor(SkillDefinitionEditor, {
      initialValue: {
        displayName: 'Activate Holy',
        cost: { statId: 'constitution', amount: 5 },
        cooldown: 10,
        percentModifiers: {
          incomingDamageReduction: 0.8,
          outgoingDamageMultiplier: 1,
          incomingHealMultiplier: 1,
          durationSec: 8,
        },
      } as SkillDefinitionData,
      gameSlug: 'test',
    });

    // Inputs render existing values; aria-labels make them findable.
    const reduction = screen.getByLabelText('Incoming damage reduction') as HTMLInputElement;
    const outgoing = screen.getByLabelText('Outgoing damage multiplier') as HTMLInputElement;
    const duration = screen.getByLabelText('Percent modifiers duration') as HTMLInputElement;

    expect(reduction.value).toBe('0.8');
    expect(outgoing.value).toBe('1');
    expect(duration.value).toBe('8');

    // Edit a value; the change propagates back to the parent.
    fireEvent.change(outgoing, { target: { value: '3' } });
    const v = getValue() as SkillDefinitionData;
    expect(v.percentModifiers?.outgoingDamageMultiplier).toBe(3);
    // Other fields preserved.
    expect(v.percentModifiers?.incomingDamageReduction).toBe(0.8);
    expect(v.percentModifiers?.durationSec).toBe(8);
  });

  it('shows a duration-mismatch warning when shielding.duration and percentModifiers.durationSec differ', () => {
    renderEditor(SkillDefinitionEditor, {
      initialValue: {
        displayName: 'Activate Holy',
        cost: { statId: 'constitution', amount: 5 },
        cooldown: 10,
        shielding: { shape: 'single', absorbAmount: 200, duration: 8 },
        percentModifiers: { incomingDamageReduction: 0.8, durationSec: 6 },
      } as SkillDefinitionData,
      gameSlug: 'test',
    });

    // Warning is rendered as role="status" so it's discoverable both for
    // assistive tech and for tests. Body should mention both numbers so
    // the author sees exactly what to reconcile.
    const warning = screen.getByRole('status');
    expect(warning.textContent).toMatch(/8/);
    expect(warning.textContent).toMatch(/6/);
    expect(warning.textContent?.toLowerCase()).toContain('mismatch');
  });

  it('does NOT show the duration-mismatch warning when values match', () => {
    renderEditor(SkillDefinitionEditor, {
      initialValue: {
        displayName: 'Activate Holy',
        cost: { statId: 'constitution', amount: 5 },
        cooldown: 10,
        shielding: { shape: 'single', absorbAmount: 200, duration: 8 },
        percentModifiers: { incomingDamageReduction: 0.8, durationSec: 8 },
      } as SkillDefinitionData,
      gameSlug: 'test',
    });

    // queryByRole returns null when absent (vs getByRole which throws).
    expect(screen.queryByRole('status')).toBeNull();
  });

  it('does NOT show the warning when only one duration source is authored', () => {
    // Only shielding.duration set, no percentModifiers.durationSec.
    renderEditor(SkillDefinitionEditor, {
      initialValue: {
        displayName: 'Activate Holy',
        cost: { statId: 'constitution', amount: 5 },
        cooldown: 10,
        shielding: { shape: 'single', absorbAmount: 200, duration: 8 },
        // percentModifiers absent — fallback path; warning shouldn't fire.
      } as SkillDefinitionData,
      gameSlug: 'test',
    });
    expect(screen.queryByRole('status')).toBeNull();
  });
});
