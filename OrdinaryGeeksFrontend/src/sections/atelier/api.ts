import { api } from '@/api/client';

export interface Vendor {
  id: string;
  name: string;
  handle: string;
  craft: string;
  location: string;
  bio: string;
  iconKey: string;
  paletteBg: string;
  paletteAccent: string;
  rating: number;
  reviewCount: number;
  services: Service[];
}

export interface Service {
  id: string;
  name: string;
  durationMinutes: number;
  priceCents: number;
}

export interface Booking {
  id: string;
  vendorId: string;
  serviceId: string;
  vendorName: string;
  serviceName: string;
  startsAt: string;
  endsAt: string;
  status: string;
  clientNote?: string;
}

// ─── Schedule / availability / calendar ─────────────────────────────────────

export interface ScheduleRule {
  id: string;
  dayOfWeek: number;     // 0-6 (Sun-Sat)
  startMinute: number;   // 0..1440, vendor-local minutes since 00:00
  endMinute: number;
  slotMinutes: number;
}

export interface TimeOff {
  id: string;
  startsAt: string;      // UTC ISO
  endsAt: string;        // UTC ISO
  reason?: string | null;
}

export interface DecideBookingBody {
  decision: 'confirm' | 'decline';
  vendorNote?: string;
  suggestedStartsAt?: string;
}

export const atApi = {
  // ─── Vendors / catalog ────────────────────────────────────────────────
  listVendors: (craft?: string, location?: string) =>
    api.get<Vendor[]>('/api/atelier/vendors', { params: { craft, location } }).then((r) => r.data),
  getVendor: (handle: string) => api.get<Vendor>(`/api/atelier/vendors/${handle}`).then((r) => r.data),

  // ─── Bookings (client + vendor scopes) ────────────────────────────────
  myBookings: () => api.get<Booking[]>('/api/atelier/bookings', { params: { role: 'client' } }).then((r) => r.data),
  vendorBookings: (vendorId?: string, status?: string) =>
    api.get<Booking[]>('/api/atelier/bookings', {
      params: { role: 'vendor', vendorId, status },
    }).then((r) => r.data),
  createBooking: (body: { vendorId: string; serviceId: string; startsAt: string; clientNote?: string }) =>
    api.post<Booking>('/api/atelier/bookings', body).then((r) => r.data),
  decideBooking: (id: string, body: DecideBookingBody) =>
    api.post<Booking>(`/api/atelier/bookings/${id}/decide`, body).then((r) => r.data),

  // ─── Vendor schedule (rules + time-off) ───────────────────────────────
  listRules: (vendorId: string) =>
    api.get<ScheduleRule[]>(`/api/atelier/vendors/${vendorId}/schedule/rules`).then((r) => r.data),
  createRule: (vendorId: string, body: Omit<ScheduleRule, 'id'>) =>
    api.post<ScheduleRule>(`/api/atelier/vendors/${vendorId}/schedule/rules`, body).then((r) => r.data),
  updateRule: (vendorId: string, ruleId: string, body: Omit<ScheduleRule, 'id'>) =>
    api.put<ScheduleRule>(`/api/atelier/vendors/${vendorId}/schedule/rules/${ruleId}`, body).then((r) => r.data),
  deleteRule: (vendorId: string, ruleId: string) =>
    api.delete<void>(`/api/atelier/vendors/${vendorId}/schedule/rules/${ruleId}`).then((r) => r.data),

  listTimeOff: (vendorId: string, from?: string, to?: string) =>
    api.get<TimeOff[]>(`/api/atelier/vendors/${vendorId}/schedule/timeoff`, { params: { from, to } }).then((r) => r.data),
  createTimeOff: (vendorId: string, body: { startsAt: string; endsAt: string; reason?: string }) =>
    api.post<TimeOff>(`/api/atelier/vendors/${vendorId}/schedule/timeoff`, body).then((r) => r.data),
  deleteTimeOff: (vendorId: string, id: string) =>
    api.delete<void>(`/api/atelier/vendors/${vendorId}/schedule/timeoff/${id}`).then((r) => r.data),
};
