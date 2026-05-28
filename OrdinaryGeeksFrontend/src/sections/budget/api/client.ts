// Section API client. Hits /api/budget/* via the shared Axios instance —
// no apiBase, no manual Authorization header. The shared `api` instance
// attaches the bearer token and the Vite proxy routes /api/* to the
// backend in dev.
//
// Convention (see OrdinaryGeeksFrontend/README.md → "Section pattern"):
// every section imports the same shared `api` from `src/api/client.ts`.
// Do not introduce a per-section axios instance.
import { api } from '../../../api/client';

// ── Wire types (match BudgetApi DTOs in OrdinaryGeeks.Budget.Models) ──────

export interface SaveBudgetRequest {
  payload: string;
  schemaVersion: number;
  expectedRevision: number | null;
}
export interface SaveBudgetResponse  { revision: number; updatedAt: string; }
export interface LoadBudgetResponse  { payload: string; schemaVersion: number; revision: number; updatedAt: string; }

export interface SubmitCaptureRequest  { payload: string; schemaVersion: number; capturedAt: string; source: string | null; }
export interface SubmitCaptureResponse { id: string; receivedAt: string; }
export interface CaptureSummary        { id: string; capturedAt: string; receivedAt: string; source: string | null; schemaVersion: number; applied: boolean; }
export interface CapturePayloadResponse { id: string; payload: string; schemaVersion: number; capturedAt: string; receivedAt: string; source: string | null; applied: boolean; }

// ── Snapshot endpoints ────────────────────────────────────────────────────

/** GET /api/budget/data — returns null on 204 (no snapshot saved yet). */
export async function loadSnapshot(): Promise<LoadBudgetResponse | null> {
  const res = await api.get<LoadBudgetResponse>('/api/budget/data', {
    validateStatus: (s: number) => s === 200 || s === 204,
  });
  return res.status === 204 ? null : res.data;
}

export async function saveSnapshot(req: SaveBudgetRequest): Promise<SaveBudgetResponse> {
  const res = await api.put<SaveBudgetResponse>('/api/budget/data', req);
  return res.data;
}

export async function deleteSnapshot(): Promise<void> {
  await api.delete('/api/budget/data');
}

// ── Capture endpoints ─────────────────────────────────────────────────────

export async function listCaptures(opts?: { onlyUnapplied?: boolean; limit?: number }): Promise<CaptureSummary[]> {
  const res = await api.get<CaptureSummary[]>('/api/budget/captures', {
    params: {
      onlyUnapplied: opts?.onlyUnapplied ?? true,
      limit: opts?.limit ?? 50,
    }
  });
  return res.data;
}

export async function getCapture(id: string): Promise<CapturePayloadResponse> {
  const res = await api.get<CapturePayloadResponse>(`/api/budget/captures/${id}`);
  return res.data;
}

/** Promotes a capture into the snapshot. Path-segmented POST (avoids IIS WebDAV). */
export async function applyCapture(id: string): Promise<SaveBudgetResponse> {
  const res = await api.post<SaveBudgetResponse>(`/api/budget/captures/${id}/apply`);
  return res.data;
}

export async function discardCapture(id: string): Promise<void> {
  await api.delete(`/api/budget/captures/${id}`);
}

export async function clearAllCaptures(): Promise<{ deleted: number }> {
  const res = await api.post<{ deleted: number }>('/api/budget/captures/clear');
  return res.data;
}
