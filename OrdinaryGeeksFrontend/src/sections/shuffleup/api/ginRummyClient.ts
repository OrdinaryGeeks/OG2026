import { api } from '@/api/client';
import type { CreateGinTableRequest, GinTableSummary } from '../types/ginRummyTypes';

export const ginRummyApi = {
  tables: () => api.get<GinTableSummary[]>('/api/shuffleup/ginrummy/tables').then((r) => r.data),
  createTable: (req: CreateGinTableRequest) =>
    api.post<{ id: string }>('/api/shuffleup/ginrummy/tables', req).then((r) => r.data),
};
