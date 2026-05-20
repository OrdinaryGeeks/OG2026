import { describe, expect, it, vi, beforeEach } from 'vitest';
import { screen, fireEvent } from '@testing-library/react';
import { renderEditor } from '@arcade/test/renderEditor';
import { ChallengeDefinitionEditor } from './ChallengeDefinitionEditor';
import type { ChallengeDefinitionData } from './types';

vi.mock('@/api/endpoints', () => ({
  dataFilesApi: {
    list: vi.fn().mockResolvedValue({ items: [], total: 0 }),
  },
}));

describe('ChallengeDefinitionEditor', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('coerces a missing scope into [\"*\"] (all games)', () => {
    const { getValue } = renderEditor(ChallengeDefinitionEditor, {
      initialValue: { steps: [{ id: 's1', type: 'eventOnce', eventKey: 'foo' }] } as ChallengeDefinitionData,
      gameSlug: 'test',
    });

    // Trigger an edit — set rewardXp.
    const numberInputs = screen.getAllByRole('spinbutton');
    const xp = numberInputs.find((i) => (i as HTMLInputElement).value === '0');
    expect(xp).toBeDefined();
    fireEvent.change(xp!, { target: { value: '100' } });

    const v = getValue() as ChallengeDefinitionData;
    expect(v.scope).toEqual(['*']);
  });

  it('switches scope mode between All games and Specific games', () => {
    const { getValue } = renderEditor(ChallengeDefinitionEditor, {
      initialValue: {
        scope: ['*'],
        steps: [{ id: 's1', type: 'eventOnce', eventKey: 'foo' }],
      } as ChallengeDefinitionData,
      gameSlug: 'test',
    });

    // Click "Specific games"
    fireEvent.click(screen.getByRole('button', { name: /specific games/i }));

    // Now there should be a chip-list input visible. Type a slug + Enter.
    const slugInput = screen.getByPlaceholderText(/game slug \+ enter/i) as HTMLInputElement;
    fireEvent.change(slugInput, { target: { value: 'tinkers-hollow' } });
    fireEvent.keyDown(slugInput, { key: 'Enter' });

    const v = getValue() as ChallengeDefinitionData;
    expect(v.scope).toEqual(['tinkers-hollow']);
  });

  it('changes step type, clearing stale fields', () => {
    const { getValue } = renderEditor(ChallengeDefinitionEditor, {
      initialValue: {
        scope: ['*'],
        steps: [{ id: 's1', type: 'eventCount', eventKey: 'enemy.killed', count: 5 }],
      } as ChallengeDefinitionData,
      gameSlug: 'test',
    });

    // Change step type from eventCount to stat. The step type select is
    // the only select with "Stat predicate" as an option.
    const selects = screen.getAllByRole('combobox');
    const stepTypeSelect = selects.find((s) =>
      Array.from(s.querySelectorAll('option')).some((o) => o.textContent === 'Stat predicate'),
    );
    expect(stepTypeSelect).toBeDefined();
    fireEvent.change(stepTypeSelect!, { target: { value: 'stat' } });

    const v = getValue() as ChallengeDefinitionData;
    expect(v.steps[0]!.type).toBe('stat');
    // 'stat' uses predicate, not eventKey/count.
    expect(v.steps[0]!.eventKey).toBeUndefined();
    expect(v.steps[0]!.count).toBeUndefined();
    expect(v.steps[0]!.predicate).toBeDefined();
  });
});
