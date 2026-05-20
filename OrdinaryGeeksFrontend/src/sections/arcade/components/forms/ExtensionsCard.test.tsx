import { describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { ExtensionsCard } from './ExtensionsCard';

/**
 * Tests for the generic `xExtensions` editor.
 *
 * <p>Surface to cover:</p>
 * <ul>
 *   <li>Renders collapsed by default when empty; expanded when populated
 *   or when there's a parse error.</li>
 *   <li>Valid JSON object → onChange called with the parsed object.</li>
 *   <li>Empty / whitespace input → onChange called with undefined.</li>
 *   <li>Invalid JSON or non-object → onChange NOT called; error displayed.</li>
 * </ul>
 */
describe('ExtensionsCard', () => {
  it('renders collapsed when value is undefined', () => {
    render(<ExtensionsCard value={undefined} onChange={() => {}} />);
    const details = screen.getByText(/Game-specific extensions/).closest('details');
    expect(details).not.toBeNull();
    expect(details!.open).toBe(false);
  });

  it('renders expanded with field count when value is populated', () => {
    render(
      <ExtensionsCard value={{ a: 1, b: 'two' }} onChange={() => {}} />,
    );
    const summary = screen.getByText(/Game-specific extensions/);
    expect(summary.textContent).toContain('2 fields');
    const details = summary.closest('details');
    expect(details!.open).toBe(true);
  });

  it('parses valid JSON object and emits onChange', () => {
    const onChange = vi.fn();
    render(<ExtensionsCard value={{ a: 1 }} onChange={onChange} />);

    const textarea = screen.getByLabelText('JSON (object)') as HTMLTextAreaElement;
    fireEvent.change(textarea, { target: { value: '{"a": 2, "newField": "ok"}' } });

    expect(onChange).toHaveBeenLastCalledWith({ a: 2, newField: 'ok' });
  });

  it('blank input clears the field by emitting onChange(undefined)', () => {
    const onChange = vi.fn();
    render(<ExtensionsCard value={{ a: 1 }} onChange={onChange} />);

    const textarea = screen.getByLabelText('JSON (object)') as HTMLTextAreaElement;
    fireEvent.change(textarea, { target: { value: '   \n  ' } });

    expect(onChange).toHaveBeenLastCalledWith(undefined);
  });

  it('rejects malformed JSON without emitting onChange', () => {
    const onChange = vi.fn();
    render(<ExtensionsCard value={undefined} onChange={onChange} />);

    // Open the details and type invalid JSON.
    const textarea = screen.getByLabelText('JSON (object)') as HTMLTextAreaElement;
    fireEvent.change(textarea, { target: { value: '{ not real json' } });

    expect(onChange).not.toHaveBeenCalled();
    expect(screen.getByRole('alert')).toBeInTheDocument();
  });

  it('rejects non-object JSON (array, string) with a clear message', () => {
    const onChange = vi.fn();
    render(<ExtensionsCard value={undefined} onChange={onChange} />);

    const textarea = screen.getByLabelText('JSON (object)') as HTMLTextAreaElement;
    fireEvent.change(textarea, { target: { value: '[1, 2, 3]' } });

    expect(onChange).not.toHaveBeenCalled();
    const alert = screen.getByRole('alert');
    expect(alert.textContent).toMatch(/object/i);
  });

  it('notifies parent of parse-error transitions via onParseErrorChange', () => {
    // The parent (DataFileEditPage) relies on this callback to gate save
    // when the textarea contains unparsed JSON. Pin the contract: null →
    // string when invalid is typed, string → null when corrected.
    const onParseErrorChange = vi.fn<(err: string | null) => void>();
    render(
      <ExtensionsCard
        value={undefined}
        onChange={() => {}}
        onParseErrorChange={onParseErrorChange}
      />,
    );
    // Initial render fires once with null (no error yet).
    expect(onParseErrorChange).toHaveBeenCalledWith(null);

    const textarea = screen.getByLabelText('JSON (object)') as HTMLTextAreaElement;

    // Invalid JSON → callback receives a non-null string.
    fireEvent.change(textarea, { target: { value: '{ not real json' } });
    const lastErr = onParseErrorChange.mock.calls.at(-1)?.[0];
    expect(lastErr).not.toBeNull();
    expect(typeof lastErr).toBe('string');

    // Fix it → callback receives null again.
    fireEvent.change(textarea, { target: { value: '{"a": 1}' } });
    expect(onParseErrorChange.mock.calls.at(-1)?.[0]).toBeNull();
  });

  it('survives upstream value change without losing user edits-in-progress', () => {
    // First render with value A. User starts typing. Re-render with same
    // value A — text should not be reset to the serialized A (since the
    // memo key is the serialized identity, not the reference).
    const onChange = vi.fn();
    const { rerender } = render(
      <ExtensionsCard value={{ a: 1 }} onChange={onChange} />,
    );
    const textarea = screen.getByLabelText('JSON (object)') as HTMLTextAreaElement;

    // User starts typing — mid-flight invalid JSON.
    fireEvent.change(textarea, { target: { value: '{ "a":' } });
    expect(screen.getByRole('alert')).toBeInTheDocument();

    // Re-render with structurally identical value (different reference).
    rerender(<ExtensionsCard value={{ a: 1 }} onChange={onChange} />);

    // Textarea should still hold the user's in-progress edit.
    expect((screen.getByLabelText('JSON (object)') as HTMLTextAreaElement).value)
      .toBe('{ "a":');
  });
});
