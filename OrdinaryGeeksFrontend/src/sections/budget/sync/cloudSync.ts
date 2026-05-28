import { create } from 'zustand';
import {
  loadSnapshot, saveSnapshot, deleteSnapshot,
  type LoadBudgetResponse,
} from '../api/client';
import {
  encryptWithPassword, decryptWithPassword, toBase64, fromBase64,
} from './crypto';
import { captureState, applyState, type AppStateSnapshot } from '../lib/state-transfer';

/**
 * Budget-section sync orchestrator.
 *
 * Auth (login/register/logout/JWT) lives in the shared OG auth store
 * (`useAuthStore` from `src/auth/authStore`). This store handles ONLY the
 * Budget-specific concerns:
 *   - the user's session password (held in memory; needed for AES-GCM
 *     key derivation; never persisted)
 *   - the last-known cloud revision (for optimistic concurrency)
 *   - the sync status surface (idle/syncing/success/error + last message)
 *   - encrypted-backup file export/import
 *
 * The Angular service combined both jobs; in the React port we split them
 * so this section conforms to architecture doc §2.2 ("Auth flows through
 * useAuthStore … don't introduce a per-section auth store").
 */

const REVISION_KEY = 'btm_sync_revision';

export type SyncStatus = 'idle' | 'syncing' | 'success' | 'error';

interface SyncStoreState {
  /** Held only in memory. Never persisted. */
  password: string | null;
  status: SyncStatus;
  message: string;

  setPassword: (pw: string | null) => void;
  hasPassword: () => boolean;
  setStatus: (status: SyncStatus, message?: string) => void;
}

export const useBudgetSyncStore = create<SyncStoreState>((set, get) => ({
  password: null,
  status: 'idle',
  message: '',
  setPassword: (pw) => set({ password: pw }),
  hasPassword: () => !!get().password,
  setStatus: (status, message = '') => set({ status, message }),
}));

// ── Cloud operations ──────────────────────────────────────────────────────

/** Encrypt the current localStorage snapshot and PUT it to the server. */
export async function saveToCloud(): Promise<void> {
  const pw = useBudgetSyncStore.getState().password;
  if (!pw) throw new Error('Password required — please re-enter on the sync screen.');

  useBudgetSyncStore.getState().setStatus('syncing');
  try {
    const snap     = captureState();
    const json     = JSON.stringify(snap);
    const blob     = await encryptWithPassword(json, pw);
    const payload  = toBase64(blob);
    const expectedRev = parseInt(localStorage.getItem(REVISION_KEY) || '0', 10) || null;

    const res = await saveSnapshot({
      payload,
      schemaVersion: 1,
      expectedRevision: expectedRev,
    });

    localStorage.setItem(REVISION_KEY, res.revision.toString());
    useBudgetSyncStore.getState().setStatus('success',
      `Saved to cloud at ${new Date(res.updatedAt).toLocaleString()}`);
  } catch (err) {
    useBudgetSyncStore.getState().setStatus('error', errMsg(err));
    throw err;
  }
}

/** Pull the encrypted blob from the server, decrypt it, and apply to localStorage. */
export async function loadFromCloud(): Promise<{ loaded: boolean; updatedAt?: string }> {
  const pw = useBudgetSyncStore.getState().password;
  if (!pw) throw new Error('Password required.');

  useBudgetSyncStore.getState().setStatus('syncing');
  try {
    const body: LoadBudgetResponse | null = await loadSnapshot();
    if (!body) {
      useBudgetSyncStore.getState().setStatus('success', 'No cloud data yet for this account.');
      return { loaded: false };
    }

    const blob = fromBase64(body.payload);
    const json = await decryptWithPassword(blob, pw);
    const snap = JSON.parse(json) as AppStateSnapshot;
    applyState(snap);

    localStorage.setItem(REVISION_KEY, body.revision.toString());
    useBudgetSyncStore.getState().setStatus('success',
      `Loaded from cloud (saved ${new Date(body.updatedAt).toLocaleString()})`);
    return { loaded: true, updatedAt: body.updatedAt };
  } catch (err) {
    useBudgetSyncStore.getState().setStatus('error', errMsg(err));
    throw err;
  }
}

export async function deleteCloudData(): Promise<void> {
  await deleteSnapshot();
  localStorage.removeItem(REVISION_KEY);
  useBudgetSyncStore.getState().setStatus('success', 'Cloud data deleted.');
}

// ── Encrypted offline backup (.btmbackup file) ────────────────────────────
// 4-byte magic "BTM1" + raw encrypted blob. Format unchanged from the
// Angular monolith so legacy backups continue to import.

const MAGIC = new TextEncoder().encode('BTM1');

export async function downloadEncryptedBackup(password: string): Promise<void> {
  const snap = captureState();
  const blob = await encryptWithPassword(JSON.stringify(snap), password);
  const out = new Uint8Array(MAGIC.length + blob.length);
  out.set(MAGIC, 0);
  out.set(blob, MAGIC.length);

  const file = new Blob([out], { type: 'application/octet-stream' });
  const url = URL.createObjectURL(file);
  const a = document.createElement('a');
  a.href = url;
  a.download = `budgetToTheMax-${new Date().toISOString().slice(0, 10)}.btmbackup`;
  a.click();
  URL.revokeObjectURL(url);
}

export async function importEncryptedBackup(file: File, password: string): Promise<void> {
  const buffer = new Uint8Array(await file.arrayBuffer());
  if (
    buffer.length < 4 ||
    buffer[0] !== 0x42 || buffer[1] !== 0x54 ||
    buffer[2] !== 0x4D || buffer[3] !== 0x31
  ) {
    throw new Error('Not a Budget encrypted backup file.');
  }
  const blob = buffer.slice(4);
  const json = await decryptWithPassword(blob, password);
  const snap = JSON.parse(json) as AppStateSnapshot;
  applyState(snap);
}

// ── Helpers ───────────────────────────────────────────────────────────────

function errMsg(err: unknown): string {
  // Axios errors expose response.status + response.data.error
  const e = err as { response?: { status?: number; data?: { error?: string } }; message?: string };
  if (e.response) {
    const s = e.response.status;
    if (s === 0 || s === undefined) return 'Could not reach the server.';
    if (s === 401) return 'Sign-in expired. Please log in again.';
    if (s === 409) return 'Cloud data is newer than your local copy. Load first, then save.';
    if (s === 429) return 'Too many capture uploads pending. Apply or clear them first.';
    const apiErr = e.response.data?.error;
    if (apiErr) return apiErr;
    return `Server error (${s}).`;
  }
  if (e.message) return e.message;
  return 'Unknown error.';
}
