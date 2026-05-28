import { api } from '@/api/client';
import type {
  CreateTableRequest, HandResultDto, LeaderboardEntry, TableSummary,
} from '../types/types';

export const shuffleUpApi = {
  wallet: () => api.get<{ chips: number }>('/api/shuffleup/wallet').then((r) => r.data),
  tables: () => api.get<TableSummary[]>('/api/shuffleup/tables').then((r) => r.data),
  createTable: (req: CreateTableRequest) =>
    api.post<{ id: string }>('/api/shuffleup/tables', req).then((r) => r.data),
  history: () => api.get<HandResultDto[]>('/api/shuffleup/history').then((r) => r.data),
  leaderboard: () => api.get<LeaderboardEntry[]>('/api/shuffleup/leaderboard').then((r) => r.data),
};
