// Casino section API client. Hits /api/casino/* through the shared Axios
// instance (src/api/client.ts) — it attaches the bearer token and the Vite
// proxy routes /api/* to the backend in dev. No per-section axios instance.
import { api } from '../../../api/client';
import type {
  SessionSummary, SessionDetail, EventDto, StatsResponse,
  StartSessionRequest, CloseSessionRequest, AddEventRequest, SessionStatus,
} from '../types/models';

export async function startSession(req: StartSessionRequest): Promise<SessionSummary> {
  const res = await api.post<SessionSummary>('/api/casino/sessions', req);
  return res.data;
}

export async function listSessions(opts?: {
  status?: SessionStatus;
  from?: string;
  to?: string;
  limit?: number;
}): Promise<SessionSummary[]> {
  const res = await api.get<SessionSummary[]>('/api/casino/sessions', { params: opts });
  return res.data;
}

export async function getSession(id: string): Promise<SessionDetail> {
  const res = await api.get<SessionDetail>(`/api/casino/sessions/${id}`);
  return res.data;
}

/** Cash out + end. Path-segmented POST (not PUT) to avoid IIS WebDAV (architecture §6). */
export async function closeSession(id: string, req: CloseSessionRequest): Promise<SessionSummary> {
  const res = await api.post<SessionSummary>(`/api/casino/sessions/${id}/close`, req);
  return res.data;
}

export async function deleteSession(id: string): Promise<void> {
  await api.delete(`/api/casino/sessions/${id}`);
}

export async function addEvent(sessionId: string, req: AddEventRequest): Promise<EventDto> {
  const res = await api.post<EventDto>(`/api/casino/sessions/${sessionId}/events`, req);
  return res.data;
}

export async function listEvents(sessionId: string): Promise<EventDto[]> {
  const res = await api.get<EventDto[]>(`/api/casino/sessions/${sessionId}/events`);
  return res.data;
}

export async function deleteEvent(sessionId: string, eventId: string): Promise<void> {
  await api.delete(`/api/casino/sessions/${sessionId}/events/${eventId}`);
}

export async function getStats(opts?: { from?: string; to?: string }): Promise<StatsResponse> {
  const res = await api.get<StatsResponse>('/api/casino/stats', { params: opts });
  return res.data;
}
