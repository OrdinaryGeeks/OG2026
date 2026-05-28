import { api } from '@/api/client';
import type { ProgressPhoto } from './progressPhotos';

export interface DiaryEntry {
  diaryEntryId: number;
  userId: string;
  authorDisplayName?: string | null;
  entryDate: string;
  title?: string | null;
  body?: string | null;
  bodyweightLbs?: number | null;
  bodyFatPct?: number | null;
  caloriesIn?: number | null;
  caloriesOut?: number | null;
  workoutsCompleted?: number | null;
  photos: ProgressPhoto[];
  sharedToGroupId?: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface CreateDiaryEntryRequest {
  entryDate: string;
  title?: string;
  body?: string;
  bodyweightLbs?: number;
  bodyFatPct?: number;
  caloriesIn?: number;
  caloriesOut?: number;
  workoutsCompleted?: number;
  progressPhotoIds?: number[];
  sharedToGroupId?: string | null;
}

export interface UpdateDiaryEntryRequest {
  entryDate?: string;
  title?: string;
  body?: string;
  bodyweightLbs?: number;
  bodyFatPct?: number;
  caloriesIn?: number;
  caloriesOut?: number;
  workoutsCompleted?: number;
  progressPhotoIds?: number[];
  sharedToGroupId?: string | null;
  unshare?: boolean;
}

export const diaryApi = {
  list: () => api.get<DiaryEntry[]>('/api/tlife/diary').then((r) => r.data),

  listForGroup: (groupId: string) =>
    api.get<DiaryEntry[]>(`/api/tlife/groups/${groupId}/diary`).then((r) => r.data),

  getOne: (id: number) =>
    api.get<DiaryEntry>(`/api/tlife/diary/${id}`).then((r) => r.data),

  create: (body: CreateDiaryEntryRequest) =>
    api.post<DiaryEntry>('/api/tlife/diary', body).then((r) => r.data),

  update: (id: number, body: UpdateDiaryEntryRequest) =>
    api.patch<DiaryEntry>(`/api/tlife/diary/${id}`, body).then((r) => r.data),

  remove: (id: number) => api.delete(`/api/tlife/diary/${id}`).then((r) => r.data),
};
