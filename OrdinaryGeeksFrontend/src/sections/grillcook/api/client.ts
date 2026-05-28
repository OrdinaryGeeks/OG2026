// Thin Axios wrappers for /api/grillcook/*. Uses the shared `api` from
// src/api/client.ts (bearer token + base URL handled there).
//
// Convention (see OrdinaryGeeksFrontend/README.md → "Section pattern"):
// every section imports the same shared `api`. Do not introduce a
// per-section axios instance.
import { api } from '../../../api/client';
import type {
  KnowledgeEntry, CreateKnowledgeRequest, UpdateKnowledgeRequest,
  CookSession, StartCookSessionRequest, UpdateCookSessionRequest, EndCookSessionRequest,
  CookingMethod, KnowledgeSource,
} from '../types/models';

// ── Knowledge ────────────────────────────────────────────────────────────

export interface ListKnowledgeParams {
  food?: string;
  method?: CookingMethod;
  source?: KnowledgeSource;
}

export async function listKnowledge(params: ListKnowledgeParams = {}): Promise<KnowledgeEntry[]> {
  const res = await api.get<KnowledgeEntry[]>('/api/grillcook/knowledge', { params });
  return res.data;
}

export async function getKnowledge(id: string): Promise<KnowledgeEntry> {
  const res = await api.get<KnowledgeEntry>(`/api/grillcook/knowledge/${id}`);
  return res.data;
}

export async function createKnowledge(req: CreateKnowledgeRequest): Promise<KnowledgeEntry> {
  const res = await api.post<KnowledgeEntry>('/api/grillcook/knowledge', req);
  return res.data;
}

export async function updateKnowledge(id: string, req: UpdateKnowledgeRequest): Promise<KnowledgeEntry> {
  const res = await api.put<KnowledgeEntry>(`/api/grillcook/knowledge/${id}`, req);
  return res.data;
}

export async function deleteKnowledge(id: string): Promise<void> {
  await api.delete(`/api/grillcook/knowledge/${id}`);
}

// ── Sessions ─────────────────────────────────────────────────────────────

export interface ListSessionsParams {
  active?: boolean;
  limit?: number;
}

export async function listSessions(params: ListSessionsParams = {}): Promise<CookSession[]> {
  const res = await api.get<CookSession[]>('/api/grillcook/sessions', { params });
  return res.data;
}

export async function getSession(id: string): Promise<CookSession> {
  const res = await api.get<CookSession>(`/api/grillcook/sessions/${id}`);
  return res.data;
}

export async function startSession(req: StartCookSessionRequest): Promise<CookSession> {
  const res = await api.post<CookSession>('/api/grillcook/sessions', req);
  return res.data;
}

export async function patchSession(id: string, req: UpdateCookSessionRequest): Promise<CookSession> {
  const res = await api.patch<CookSession>(`/api/grillcook/sessions/${id}`, req);
  return res.data;
}

export async function endSession(id: string, req: EndCookSessionRequest): Promise<CookSession> {
  const res = await api.post<CookSession>(`/api/grillcook/sessions/${id}/end`, req);
  return res.data;
}

export async function deleteSession(id: string): Promise<void> {
  await api.delete(`/api/grillcook/sessions/${id}`);
}
