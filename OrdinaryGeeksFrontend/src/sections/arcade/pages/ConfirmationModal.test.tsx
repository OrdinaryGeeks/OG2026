import { describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { ConfirmationModal } from './AdminPlayersPage';
import type { AdminPlayerSummary } from '@arcade/types/api';

/**
 * Tests for the promote/demote confirmation modal.
 *
 * <p>Surface to pin:</p>
 * <ul>
 *   <li>Escape closes the modal (Cancel) — fixes the prior a11y miss.</li>
 *   <li>Escape is ignored while a mutation is in-flight (matches the
 *   <code>disabled={isPending}</code> Cancel button).</li>
 *   <li>Cancel button gets focus on mount — safer default so Enter never
 *   confirms a privilege change without a deliberate Tab.</li>
 *   <li>Outside-click still cancels; inside-click still doesn't.</li>
 *   <li>Dialog has <code>aria-labelledby</code> pointing at the title.</li>
 * </ul>
 */
function makeTarget(overrides: Partial<AdminPlayerSummary> = {}): AdminPlayerSummary {
  return {
    id: 'p1',
    displayName: 'alice',
    email: 'alice@example.com',
    isAdmin: false,
    createdAt: '2026-01-01T00:00:00Z',
    ...overrides,
  };
}

describe('ConfirmationModal', () => {
  it('calls onCancel when Escape is pressed', () => {
    const onCancel = vi.fn();
    render(
      <ConfirmationModal
        target={makeTarget()}
        action="promote"
        isSelf={false}
        isPending={false}
        onCancel={onCancel}
        onConfirm={() => {}}
      />,
    );

    fireEvent.keyDown(document, { key: 'Escape' });
    expect(onCancel).toHaveBeenCalledTimes(1);
  });

  it('ignores Escape while a mutation is in-flight', () => {
    // Cancel button is disabled while pending; Escape must match that
    // semantics or the user could abandon an in-flight promote/demote
    // without UI feedback.
    const onCancel = vi.fn();
    render(
      <ConfirmationModal
        target={makeTarget({ isAdmin: true })}
        action="demote"
        isSelf={false}
        isPending={true}
        onCancel={onCancel}
        onConfirm={() => {}}
      />,
    );

    fireEvent.keyDown(document, { key: 'Escape' });
    expect(onCancel).not.toHaveBeenCalled();
  });

  it('focuses the Cancel button on mount', () => {
    // Confirms the safer-default: a stray Enter at modal open hits Cancel,
    // not the destructive Promote/Demote action.
    render(
      <ConfirmationModal
        target={makeTarget()}
        action="promote"
        isSelf={false}
        isPending={false}
        onCancel={() => {}}
        onConfirm={() => {}}
      />,
    );

    const cancel = screen.getByRole('button', { name: 'Cancel' });
    expect(cancel).toHaveFocus();
  });

  it('cancels on backdrop click but not on dialog-content click', () => {
    const onCancel = vi.fn();
    const onConfirm = vi.fn();
    render(
      <ConfirmationModal
        target={makeTarget()}
        action="promote"
        isSelf={false}
        isPending={false}
        onCancel={onCancel}
        onConfirm={onConfirm}
      />,
    );

    const dialog = screen.getByRole('dialog');
    // Click the backdrop itself.
    fireEvent.click(dialog);
    expect(onCancel).toHaveBeenCalledTimes(1);

    // Click inside the dialog (on the heading) — should not propagate to the backdrop.
    onCancel.mockClear();
    fireEvent.click(screen.getByRole('heading', { level: 3 }));
    expect(onCancel).not.toHaveBeenCalled();
    expect(onConfirm).not.toHaveBeenCalled();
  });

  it('declares aria-labelledby pointing at its title', () => {
    // A screen reader announcing the dialog should read the title; the
    // labelledby contract lets it do so without ambiguity.
    render(
      <ConfirmationModal
        target={makeTarget({ displayName: 'bob' })}
        action="demote"
        isSelf={false}
        isPending={false}
        onCancel={() => {}}
        onConfirm={() => {}}
      />,
    );

    const dialog = screen.getByRole('dialog');
    const labelledBy = dialog.getAttribute('aria-labelledby');
    expect(labelledBy).toBeTruthy();
    const heading = document.getElementById(labelledBy!);
    expect(heading).not.toBeNull();
    expect(heading!.textContent).toContain('Demote bob');
  });
});
