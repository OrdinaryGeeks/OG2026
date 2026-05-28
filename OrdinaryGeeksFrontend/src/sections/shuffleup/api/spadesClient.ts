import { api } from '@/api/client';
import type { CreateSpadesTableRequest, SpadesTableSummary } from '../types/spadesTypes';

export const spadesApi = {
  tables: () => api.get<SpadesTableSummary[]>('/api/shuffleup/spades/tables').then((r) => r.data),
  createTable: (req: CreateSpadesTableRequest) =>
    api.post<{ id: string }>('/api/shuffleup/spades/tables', req).then((r) => r.data),
};
