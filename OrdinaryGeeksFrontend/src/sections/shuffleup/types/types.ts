// Wire types mirroring OrdinaryGeeks.ShuffleUp.Dtos (camelCase over SignalR + REST).

export type RoundPhase = 'Betting' | 'PlayerTurns' | 'DealerPlay' | 'Settled';

export interface HandDto {
  cards: string[];
  value: number;
  isSoft: boolean;
  isBust: boolean;
  isBlackjack: boolean;
  isResolved: boolean;
  wager: number;
  outcome: string;
  isDoubled: boolean;
  fromSplit: boolean;
}

export interface SeatDto {
  index: number;
  occupied: boolean;
  userId: string | null;
  displayName: string;
  isBot: boolean;
  pendingBet: number;
  hands: HandDto[];
  isActive: boolean;
  activeHandIndex: number;
}

export interface DealerDto {
  cards: string[];
  value: number;
  holeHidden: boolean;
}

export interface LegalActions {
  canHit: boolean;
  canStand: boolean;
  canDouble: boolean;
  canSplit: boolean;
}

export interface TableState {
  id: string;
  name: string;
  phase: RoundPhase;
  roundId: string;
  currentSeatIndex: number;
  currentUserId: string | null;
  minBet: number;
  maxBet: number;
  dealer: DealerDto;
  seats: SeatDto[];
  actions: LegalActions | null;
}

export interface TableSummary {
  id: string;
  name: string;
  seatsTaken: number;
  maxSeats: number;
  phase: string;
  minBet: number;
  maxBet: number;
}

export interface HandResultDto {
  id: number;
  tableId: string;
  outcome: string;
  wagered: number;
  netChips: number;
  playedAt: string;
}

export interface LeaderboardEntry {
  userId: string;
  chips: number;
}

export interface CreateTableRequest {
  name: string;
  vsComputer: boolean;
  botCount: number;
  maxSeats: number;
  minBet: number;
  maxBet: number;
  displayName: string;
}
