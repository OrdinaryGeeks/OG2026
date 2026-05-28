import { api } from '@/api/client';

export interface AdminUserRow {
  id: string;
  email: string;
  displayName: string | null;
  createdAt: string;
  lastLoginAt: string | null;
  isAdmin: boolean;
  isCurrentUser: boolean;
  roles: string[];
  sections: string[];
}

export interface AdminUsersResponse {
  totalAdmins: number;
  users: AdminUserRow[];
}

/** What the server reports after a delete — per-section row /
 * R2-object counts so the operator sees exactly what got reaped. */
export interface UserDataPurgeReport {
  sectionName: string;
  rowsDeleted: number;
  objectsDeleted: number;
  byTable: Record<string, number>;
  warnings: string[];
}

export interface DeleteUserResult {
  sectionReports: UserDataPurgeReport[];
  totalRowsDeleted: number;
  totalObjectsDeleted: number;
}

export const adminUsersApi = {
  list: () =>
    api.get<AdminUsersResponse>('/api/admin/users').then((r) => r.data),

  getOne: (id: string) =>
    api.get<AdminUserRow>(`/api/admin/users/${id}`).then((r) => r.data),

  promote: (id: string) =>
    api.post(`/api/admin/users/${id}/promote`).then((r) => r.status),

  demote: (id: string) =>
    api.post(`/api/admin/users/${id}/demote`).then((r) => r.status),

  remove: (id: string) =>
    api.delete<DeleteUserResult>(`/api/admin/users/${id}`).then((r) => r.data),
};
