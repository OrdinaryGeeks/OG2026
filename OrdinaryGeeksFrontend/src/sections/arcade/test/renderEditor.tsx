/**
 * Test helpers for the admin editors.
 *
 * <p>Most editors live inside a TanStack Query provider in the running app.
 * Tests need the same — without a QueryClient in context, any
 * <code>useQuery</code> call throws. We provide a fresh client per render
 * (no shared state between tests).</p>
 *
 * <p>Editors take an <code>EditorProps</code> shape:
 * <code>{ value, onChange, disabled?, gameSlug? }</code>. Tests typically
 * want to:
 *   - Render with an initial value
 *   - Drive the editor's UI
 *   - Inspect what the editor passed to onChange
 *
 * <code>renderEditor</code> wraps that pattern: it owns the
 * <code>value</code> state internally so the editor's onChange-driven
 * updates round-trip correctly, and exposes a getter for the latest value
 * the test can assert against.</p>
 */
import React, { useState } from 'react';
import { render, type RenderResult } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';

export interface EditorTestProps {
  initialValue?: unknown;
  disabled?: boolean;
  gameSlug?: string;
}

export interface RenderedEditor extends RenderResult {
  /** The latest value the editor passed to onChange — or initialValue if no change yet. */
  getValue: () => unknown;
  /** Number of onChange calls since render. Useful for assertions like "exactly N updates." */
  getChangeCount: () => number;
}

type EditorComponent = React.ComponentType<{
  value: unknown;
  onChange: (next: unknown) => void;
  disabled?: boolean;
  gameSlug?: string;
}>;

export function renderEditor(
  Editor: EditorComponent,
  props: EditorTestProps = {},
): RenderedEditor {
  const { initialValue, disabled, gameSlug } = props;

  // Box for the latest value. Updated via onChange. We keep both a state
  // (drives re-render) and a ref-style box (read by the test before unmount
  // when the test has already torn down the rendered tree).
  let latest: unknown = initialValue;
  let changeCount = 0;

  function Wrapper() {
    const [value, setValue] = useState<unknown>(initialValue);
    return (
      <Editor
        value={value}
        onChange={(next) => {
          latest = next;
          changeCount += 1;
          setValue(next);
        }}
        disabled={disabled}
        gameSlug={gameSlug}
      />
    );
  }

  // Fresh QueryClient per render. Disable retries so a missing API mock
  // turns into a single error, not an exponential-backoff cascade.
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: { retry: false, gcTime: 0, staleTime: 0 },
      mutations: { retry: false },
    },
  });

  const rendered = render(
    <QueryClientProvider client={queryClient}>
      <Wrapper />
    </QueryClientProvider>,
  );

  return {
    ...rendered,
    getValue: () => latest,
    getChangeCount: () => changeCount,
  };
}
