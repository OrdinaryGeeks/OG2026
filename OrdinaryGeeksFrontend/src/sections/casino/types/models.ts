// Wire types — mirror the DTOs in OrdinaryGeeks.Casino.Models (Dtos.cs).

export type SessionStatus = 'Open' | 'Closed';

export interface SessionSummary {
  id: string;
  casinoName: string;
  primaryGame: string | null;
  buyIn: number;
  cashOut: number | null;
  net: number;
  pointsEarned: number;
  startedAt: string;
  endedAt: string | null;
  durationMinutes: number;
  status: SessionStatus;
  eventCount: number;
}

export interface EventDto {
  id: string;
  sessionId: string;
  game: string;
  amount: number;
  points: number;
  note: string | null;
  at: string;
}

export interface SessionDetail {
  session: SessionSummary;
  events: EventDto[];
}

export interface GameBreakdown {
  game: string;
  net: number;
  count: number;
  points: number;
}

export interface CasinoBreakdown {
  casinoName: string;
  net: number;
  sessions: number;
}

export interface StatsResponse {
  sessionCount: number;
  openSessionCount: number;
  totalBuyIn: number;
  totalCashOut: number;
  netResult: number;
  totalPoints: number;
  totalTimeMinutes: number;
  byGame: GameBreakdown[];
  byCasino: CasinoBreakdown[];
}

export interface StartSessionRequest {
  casinoName: string;
  buyIn: number;
  primaryGame?: string | null;
  startedAt?: string | null;
  notes?: string | null;
}

export interface CloseSessionRequest {
  cashOut: number;
  endedAt?: string | null;
}

export interface AddEventRequest {
  game: string;
  amount: number;
  points: number;
  note?: string | null;
  at?: string | null;
}

// Common games the client suggests; the field is free text on the backend.
export const COMMON_GAMES = [
  'Roulette', 'Blackjack', 'Slots', 'Craps', 'Poker', 'Baccarat', 'Other',
] as const;
