import { api } from '@/api/client';

export interface Item {
  id: number;
  slug: string;
  canonicalName: string;
  brand?: string;
  category?: string;
  defaultImageUrl?: string;
}

export interface PriceEntry {
  id: number;
  itemId: number;
  retailerId: number;
  price: number;
  currency: string;
  observedAt: string;
  photoUrl?: string;
}

export interface Watchlist {
  id: number;
  itemId: number;
  itemName: string;
  thresholdPct?: number;
}

export interface NotificationEvent {
  id: number;
  kind: string;
  itemId: number;
  itemName: string;
  body: string;
  createdAt: string;
  readAt?: string | null;
}

export const ppApi = {
  searchItems: (q: string) => api.get<Item[]>('/api/priceproof/items/search', { params: { q } }).then((r) => r.data),
  getItem: (slug: string) => api.get<Item>(`/api/priceproof/items/by-slug/${slug}`).then((r) => r.data),
  getItemBundle: (itemId: number) =>
    api.get<{ item: Item; prices: PriceEntry[]; analysis?: unknown }>(`/api/priceproof/public/items/${itemId}`).then((r) => r.data),
  submitPrice: (itemId: number, body: FormData) =>
    api.post(`/api/priceproof/items/${itemId}/prices`, body, { headers: { 'Content-Type': 'multipart/form-data' } }).then((r) => r.data),
  listWatchlist: () => api.get<Watchlist[]>('/api/priceproof/watchlist').then((r) => r.data),
  addToWatchlist: (itemId: number, thresholdPct?: number) =>
    api.post<Watchlist>('/api/priceproof/watchlist', { itemId, thresholdPct }).then((r) => r.data),
  removeFromWatchlist: (id: number) => api.delete(`/api/priceproof/watchlist/${id}`).then((r) => r.data),
  listNotifications: () => api.get<NotificationEvent[]>('/api/priceproof/notifications').then((r) => r.data),
  registerDevice: (token: string, platform: string) =>
    api.post('/api/priceproof/devices', { token, platform }).then((r) => r.data),
  reportPrice: (priceId: number, reason: string) =>
    api.post(`/api/priceproof/prices/${priceId}/reports`, { reason }).then((r) => r.data),
  listReports: () => api.get<unknown[]>('/api/priceproof/admin/reports').then((r) => r.data),
  moderateReport: (id: number, action: 'uphold' | 'dismiss') =>
    api.post(`/api/priceproof/admin/reports/${id}/${action}`).then((r) => r.data),
};
