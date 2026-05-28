import { api } from '@/api/client';
import type { CreateHeartsTableRequest, HeartsTableSummary } from '../types/heartsTypes';

export const heartsApi = {
  tables: () => api.get<HeartsTableSummary[]>('/api/shuffleup/hearts/tables').then((r) => r.data),
  createTable: (req: CreateHeartsTableRequest) =>
    api.post<{ id: string }>('/api/shuffleup/hearts/tables', req).then((r) => r.data),
};
