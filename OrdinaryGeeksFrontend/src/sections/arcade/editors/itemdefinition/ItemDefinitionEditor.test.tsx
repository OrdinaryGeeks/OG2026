import { describe, expect, it, vi, beforeEach } from 'vitest';
import { screen, fireEvent, within } from '@testing-library/react';
import { renderEditor } from '@arcade/test/renderEditor';
import { ItemDefinitionEditor } from './ItemDefinitionEditor';
import { defaultItemData, type ItemDefinitionData } from './types';

/**
 * Tests for ItemDefinitionEditor.
 *
 * <p>Selector style: this test file uses <code>getByLabelText</code> /
 * <code>getByRole(name)</code> queries where labels are properly bound to
 * controls. These are the canonical Testing Library queries — they exercise
 * the same code path a screen reader uses, so a test that passes also
 * proves the label association works. Falls back to position-based queries
 * only where the migration to label-bound controls hasn't reached yet
 * (notably the per-row controls inside dynamic arrays).</p>
 */
vi.mock('@/api/endpoints', () => ({
  dataFilesApi: {
    list: vi.fn().mockResolvedValue({ items: [], total: 0 }),
  },
}));

describe('ItemDefinitionEditor', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('reveals the Armor card only when category is armor', () => {
    const { getValue } = renderEditor(ItemDefinitionEditor, {
      initialValue: defaultItemData(),
      gameSlug: 'test',
    });

    // Initially category=misc, no Armor card.
    expect(screen.queryByText('Armor', { selector: 'h3' })).toBeNull();

    // Use the label-bound Category select.
    const categorySelect = screen.getByLabelText('Category', { selector: 'select' });
    fireEvent.change(categorySelect, { target: { value: 'armor' } });

    expect(screen.getByText('Armor', { selector: 'h3' })).toBeInTheDocument();

    const v = getValue() as ItemDefinitionData;
    expect(v.category).toBe('armor');
    expect(v.armorTypeId).toBeUndefined();    // not auto-set by category change
  });

  it('forces maxStack=1 when stackable is toggled off', () => {
    const { getValue } = renderEditor(ItemDefinitionEditor, {
      initialValue: {
        ...defaultItemData(),
        stackable: true,
        maxStack: 99,
      } as ItemDefinitionData,
      gameSlug: 'test',
    });

    // Stackable is a wrapping-label checkbox (label wraps input + text);
    // getByRole('checkbox') uniquely identifies the first one — the
    // useEffect toggle is hidden until enabled. Position-based query is
    // safe because the layout is stable.
    const stackable = screen.getByRole('checkbox');
    expect(stackable).toBeChecked();
    fireEvent.click(stackable);

    const v = getValue() as ItemDefinitionData;
    expect(v.stackable).toBe(false);
    // After toggling off, maxStack snaps back to 1 — verified via the
    // label-bound input rather than via getValue alone.
    expect(v.maxStack).toBe(1);
    const maxStack = screen.getByLabelText('Max stack') as HTMLInputElement;
    expect(maxStack.value).toBe('1');
  });

  it('shows toggleable Use Effect card', () => {
    const { getValue } = renderEditor(ItemDefinitionEditor, {
      initialValue: defaultItemData(),
      gameSlug: 'test',
    });

    const useEffectHeading = screen.getByText('Use effect', { selector: 'h3' });
    const useEffectCard = useEffectHeading.closest('.card') as HTMLElement;
    expect(useEffectCard).toBeTruthy();
    const toggle = within(useEffectCard).getByRole('checkbox');
    expect(toggle).not.toBeChecked();
    fireEvent.click(toggle);

    const v = getValue() as ItemDefinitionData;
    expect(v.useEffect).toBeDefined();
    expect(v.useEffect?.kind).toBe('heal');

    // Now the kind select should be label-bound and the heal-amount field
    // should be discoverable by its label.
    const kindSelect = screen.getByLabelText('Effect kind', { selector: 'select' });
    expect((kindSelect as HTMLSelectElement).value).toBe('heal');
    expect(screen.getByLabelText('Heal amount')).toBeInTheDocument();
  });

  it('binds labels to their controls via htmlFor', () => {
    // Direct a11y assertion: each labelled field has a stable id and the
    // <label htmlFor> matches the control's id. Locks in the contract that
    // label-bound selectors will work for screen readers and tests alike.
    renderEditor(ItemDefinitionEditor, {
      initialValue: defaultItemData(),
      gameSlug: 'test',
    });

    for (const labelText of ['Display name', 'Description', 'Category', 'Rarity', 'Vendor value']) {
      const control = screen.getByLabelText(labelText);
      expect(control).toBeInTheDocument();
      // The control must have an id (otherwise the binding can't work).
      expect(control.id).toBeTruthy();
      // And there must be a <label htmlFor> pointing to it.
      const label = document.querySelector(`label[for="${control.id}"]`);
      expect(label, `<label htmlFor="${control.id}"> for "${labelText}"`).not.toBeNull();
    }
  });

  it('wires aria-describedby on the Category select to its help text', () => {
    // The Category field renders dynamic help text describing the meaning of
    // each category. The select must reference it via aria-describedby so a
    // screen reader announces the help text together with the field value.
    renderEditor(ItemDefinitionEditor, {
      initialValue: defaultItemData(),
      gameSlug: 'test',
    });

    const categorySelect = screen.getByLabelText('Category', { selector: 'select' });
    const describedBy = categorySelect.getAttribute('aria-describedby');
    expect(describedBy, 'Category select must have aria-describedby').toBeTruthy();
    const helpSpan = document.getElementById(describedBy!);
    expect(helpSpan, `help span with id="${describedBy}" must exist`).not.toBeNull();
    expect(helpSpan!.textContent ?? '').not.toBe('');
  });
});
