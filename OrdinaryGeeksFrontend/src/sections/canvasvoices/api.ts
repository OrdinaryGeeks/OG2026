import { api } from '@/api/client';

export interface Group {
  id: string;
  name: string;
  description: string;
  ownerId: string;
  visibility: 'public' | 'private';
  inviteCode?: string | null;
  createdAt: string;
  memberCount: number;
  callerRole?: 'admin' | 'member' | null;
}

export interface Membership {
  id: string;
  groupId: string;
  userId: string;
  role: 'admin' | 'member';
  joinedAt: string;
}

export interface CvLocation {
  id: string;
  groupId: string;
  name: string;
  address: string;
  latitude: number;
  longitude: number;
  createdByUserId: string;
  notes: string;
  createdAt: string;
}

export interface CvEvent {
  id: string;
  groupId: string;
  locationId: string;
  locationName?: string | null;
  title: string;
  description: string;
  occurredAt: string;
  status: 'pending' | 'approved' | 'rejected';
  proposedByUserId: string;
  decidedByUserId?: string | null;
  decidedAt?: string | null;
  decisionNote?: string | null;
  createdAt: string;
}

export interface CheckIn {
  id: string;
  userId: string;
  groupId?: string | null;
  locationId?: string | null;
  latitude: number;
  longitude: number;
  capturedAt: string;
  notes: string;
}

export const cvApi = {
  listGroups: (onlyMine = false) =>
    api.get<Group[]>('/api/canvasvoices/groups', { params: { onlyMine } }).then((r) => r.data),
  getGroup: (id: string) => api.get<Group>(`/api/canvasvoices/groups/${id}`).then((r) => r.data),
  createGroup: (body: { name: string; description: string; visibility: 'public' | 'private' }) =>
    api.post<Group>('/api/canvasvoices/groups', body).then((r) => r.data),
  updateGroup: (id: string, body: { name: string; description: string; visibility: 'public' | 'private' }) =>
    api.put<Group>(`/api/canvasvoices/groups/${id}`, body).then((r) => r.data),
  rotateInvite: (id: string) =>
    api.post<Group>(`/api/canvasvoices/groups/${id}/rotate-invite`).then((r) => r.data),
  joinByCode: (inviteCode: string) =>
    api.post<Group>('/api/canvasvoices/groups/join', { inviteCode }).then((r) => r.data),
  joinPublic: (id: string) =>
    api.post<Group>(`/api/canvasvoices/groups/${id}/join-public`).then((r) => r.data),
  leave: (id: string) =>
    api.post<void>(`/api/canvasvoices/groups/${id}/leave`).then((r) => r.data),
  listMembers: (id: string) =>
    api.get<Membership[]>(`/api/canvasvoices/groups/${id}/members`).then((r) => r.data),
  setMemberRole: (id: string, userId: string, role: 'admin' | 'member') =>
    api.put<Membership>(`/api/canvasvoices/groups/${id}/members/${userId}`, JSON.stringify(role), {
      headers: { 'Content-Type': 'application/json' },
    }).then((r) => r.data),

  listLocations: (groupId: string) =>
    api.get<CvLocation[]>(`/api/canvasvoices/groups/${groupId}/locations`).then((r) => r.data),
  createLocation: (groupId: string, body: { name: string; address: string; latitude: number; longitude: number; notes: string }) =>
    api.post<CvLocation>(`/api/canvasvoices/groups/${groupId}/locations`, body).then((r) => r.data),
  deleteLocation: (groupId: string, id: string) =>
    api.delete<void>(`/api/canvasvoices/groups/${groupId}/locations/${id}`).then((r) => r.data),

  listEvents: (groupId: string, status?: 'pending' | 'approved' | 'rejected') =>
    api.get<CvEvent[]>(`/api/canvasvoices/groups/${groupId}/events`, { params: { status } }).then((r) => r.data),
  proposeEvent: (groupId: string, body: { locationId: string; title: string; description: string; occurredAt: string }) =>
    api.post<CvEvent>(`/api/canvasvoices/groups/${groupId}/events`, body).then((r) => r.data),
  decideEvent: (groupId: string, id: string, body: { decision: 'approve' | 'reject'; note?: string }) =>
    api.post<CvEvent>(`/api/canvasvoices/groups/${groupId}/events/${id}/decide`, body).then((r) => r.data),
  deleteEvent: (groupId: string, id: string) =>
    api.delete<void>(`/api/canvasvoices/groups/${groupId}/events/${id}`).then((r) => r.data),

  myCheckIns: (groupId?: string, take = 100) =>
    api.get<CheckIn[]>('/api/canvasvoices/checkins/mine', { params: { groupId, take } }).then((r) => r.data),
  groupCheckIns: (groupId: string, since?: string) =>
    api.get<CheckIn[]>(`/api/canvasvoices/checkins/group/${groupId}`, { params: { since } }).then((r) => r.data),
  createCheckIn: (body: { groupId?: string | null; locationId?: string | null; latitude: number; longitude: number; capturedAt?: string; notes?: string }) =>
    api.post<CheckIn>('/api/canvasvoices/checkins', body).then((r) => r.data),
  deleteCheckIn: (id: string) =>
    api.delete<void>(`/api/canvasvoices/checkins/${id}`).then((r) => r.data),
};
