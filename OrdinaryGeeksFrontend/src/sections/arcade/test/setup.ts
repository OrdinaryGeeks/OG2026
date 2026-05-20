/**
 * Global test setup.
 *
 * <p>Runs once before every test file. Adds <code>@testing-library/jest-dom</code>
 * matchers (toBeInTheDocument, etc.) to Vitest's expect, and registers an
 * automatic cleanup so tests don't leak DOM nodes into each other. RTL's
 * cleanup runs at the framework level when imported via this setup, but
 * we additionally call it in afterEach to be defensive against helpers
 * that bypass the standard render() flow.</p>
 */
import '@testing-library/jest-dom/vitest';
import { afterEach } from 'vitest';
import { cleanup } from '@testing-library/react';

afterEach(() => {
  cleanup();
});

// Stub window.matchMedia for components that read media-query state in
// useEffect. RTL/jsdom doesn't ship one by default and a missing matchMedia
// is a common silent failure.
if (typeof window !== 'undefined' && !window.matchMedia) {
  // @ts-expect-error -- assigning a minimal stub
  window.matchMedia = (query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addEventListener: () => {},
    removeEventListener: () => {},
    addListener: () => {},     // deprecated but still used by some libs
    removeListener: () => {},
    dispatchEvent: () => false,
  });
}
