import { api } from '@/api/client';
import type { CreatePokerTableRequest, PokerTableSummary } from '../types/pokerTypes';

export const pokerApi = {
  tables: () => api.get<PokerTableSummary[]>('/api/shuffleup/poker/tables').then((r) => r.data),
  createTable: (req: CreatePokerTableRequest) =>
    api.post<{ id: string }>('/api/shuffleup/poker/tables', req).then((r) => r.data),
};
