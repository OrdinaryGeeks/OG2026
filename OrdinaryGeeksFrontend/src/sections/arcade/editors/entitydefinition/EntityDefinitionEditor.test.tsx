import { describe, expect, it, vi, beforeEach } from 'vitest';
import { screen, fireEvent } from '@testing-library/react';
import { renderEditor } from '@arcade/test/renderEditor';
import { EntityDefinitionEditor } from './EntityDefinitionEditor';
import type { EntityDefinitionData } from './types';

vi.mock('@/api/endpoints', () => ({
  dataFilesApi: {
    list: vi.fn().mockResolvedValue({ items: [], total: 0 }),
  },
}));

describe('EntityDefinitionEditor', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('switches between tabs', () => {
    const { getValue } = renderEditor(EntityDefinitionEditor, {
      initialValue: { displayName: 'Goblin', faction: 'hostile' } as EntityDefinitionData,
      gameSlug: 'test',
    });

    // Identity tab is active by default — display name input is visible.
    expect(screen.getByDisplayValue('Goblin')).toBeInTheDocument();

    // Click Behavior tab.
    fireEvent.click(screen.getByRole('button', { name: /behavior/i }));

    // Now we should see the "Behavior tree" label and the suggestion buttons.
    expect(screen.getByText(/Behavior tree/i)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /\+ Patrol/i })).toBeInTheDocument();

    // The Identity input should NOT be in the document now (tabs are conditional).
    expect(screen.queryByDisplayValue('Goblin')).toBeNull();

    // Click Identity tab again.
    fireEvent.click(screen.getByRole('button', { name: /^identity$/i }));
    expect(screen.getByDisplayValue('Goblin')).toBeInTheDocument();

    void getValue;
  });

  it('appends to behaviorTree via built-in suggestion buttons', () => {
    const { getValue } = renderEditor(EntityDefinitionEditor, {
      initialValue: { displayName: 'Goblin', faction: 'hostile' } as EntityDefinitionData,
      gameSlug: 'test',
    });

    fireEvent.click(screen.getByRole('button', { name: /behavior/i }));

    // Click "+ Patrol" suggestion. Then "+ Aggressive".
    fireEvent.click(screen.getByRole('button', { name: /\+ Patrol/i }));
    fireEvent.click(screen.getByRole('button', { name: /\+ Aggressive/i }));

    const v = getValue() as EntityDefinitionData;
    expect(v.behaviorTree).toEqual(['Patrol', 'Aggressive']);

    // Patrol is now in the list — its suggestion button should be disabled.
    expect(screen.getByRole('button', { name: /\+ Patrol/i })).toBeDisabled();
  });

  it('updates faction via the label-bound dropdown', () => {
    const { getValue } = renderEditor(EntityDefinitionEditor, {
      initialValue: { displayName: 'NPC', faction: 'hostile' } as EntityDefinitionData,
      gameSlug: 'test',
    });

    const factionSelect = screen.getByLabelText('Faction');
    expect((factionSelect as HTMLSelectElement).value).toBe('hostile');
    fireEvent.change(factionSelect, { target: { value: 'friendly' } });

    const v = getValue() as EntityDefinitionData;
    expect(v.faction).toBe('friendly');
  });
});
