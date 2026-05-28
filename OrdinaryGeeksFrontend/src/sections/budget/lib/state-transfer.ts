/**
 * Full app-state snapshot — captures every localStorage key used by the Budget
 * section so the complete state can be exported as JSON and imported on another
 * machine (or sent to the cloud as the encrypted payload).
 *
 * IMPORTANT: the keys are intentionally identical to the Angular monolith's
 * keys (`btm_*`), so a JSON backup exported by the old app loads cleanly here.
 * Do not rename them — that would orphan everyone's existing backups.
 */

export const ALL_KEYS = [
  // Core data
  'btm_incomes',
  'btm_bills',
  'btm_expenses',
  'btm_goal',
  // Allocations & accountability
  'btm_allocs',
  'btm_accountability',
  // Weekly cash-flow settings & decisions
  'btm_wv_bal',
  'btm_wv_start',
  'btm_wv_weeks',
  'btm_wv_biref',
  'btm_wv_plan',
  'btm_wv_locks',
  'btm_wv_paid',
  'btm_wv_done',
  'btm_wv_balance_overrides',
  'btm_wv_cash_overrides',
  // FICO/VantageScore calculator state
  'btm_fico_state',
] as const;

export interface AppStateSnapshot {
  version: 1;
  exported: string;          // ISO timestamp
  data: Record<string, unknown>;
}

export function captureState(): AppStateSnapshot {
  const data: Record<string, unknown> = {};
  for (const key of ALL_KEYS) {
    const raw = localStorage.getItem(key);
    if (raw !== null) {
      try { data[key] = JSON.parse(raw); }
      catch { data[key] = raw; }
    }
  }
  return { version: 1, exported: new Date().toISOString(), data };
}

export function downloadState(): void {
  const snap = captureState();
  const json = JSON.stringify(snap, null, 2);
  const blob = new Blob([json], { type: 'application/json' });
  const url  = URL.createObjectURL(blob);
  const a    = document.createElement('a');
  a.href     = url;
  a.download = `budgetToTheMax-${new Date().toISOString().slice(0, 10)}.json`;
  a.click();
  URL.revokeObjectURL(url);
}

export function readStateFile(file: File): Promise<AppStateSnapshot> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = e => {
      try {
        const snap = JSON.parse(e.target!.result as string) as AppStateSnapshot;
        if (snap.version !== 1 || typeof snap.data !== 'object' || !snap.exported) {
          reject(new Error('File does not look like a Budget backup.'));
        } else {
          resolve(snap);
        }
      } catch {
        reject(new Error('Could not parse file — make sure it is a valid .json backup.'));
      }
    };
    reader.onerror = () => reject(new Error('Could not read file.'));
    reader.readAsText(file);
  });
}

/** Write a snapshot back into localStorage (clears known keys first). */
export function applyState(snap: AppStateSnapshot): void {
  for (const key of ALL_KEYS) localStorage.removeItem(key);
  for (const [key, value] of Object.entries(snap.data)) {
    if ((ALL_KEYS as readonly string[]).includes(key)) {
      localStorage.setItem(key, JSON.stringify(value));
    }
  }
}
