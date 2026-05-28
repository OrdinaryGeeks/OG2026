// Wire types mirroring OrdinaryGeeks.ShuffleUp.Dtos Spades records (camelCase).

export type SpadesPhase =
  | 'WaitingForPlayers' | 'Bidding' | 'Playing' | 'HandComplete' | 'GameOver';

export interface SpadesSeat {
  index: number;
  occupied: boolean;
  userId: string | null;
  displayName: string;
  isBot: boolean;
  team: number;
  bid: number | null;
  tricksWon: number;
  cardCount: number;
  isDealer: boolean;
  hand: string[] | null;        // populated only for your own seat
  legalCards: string[] | null;  // populated only on your turn
}

export interface TrickPlay {
  seat: number;
  card: string;
}

export interface TeamHandResult {
  team: number;
  bid: number;
  tricks: number;
  delta: number;
  madeContract: boolean;
  nilSuccess: number;
  nilFailed: number;
}

export interface SpadesState {
  id: string;
  name: string;
  phase: SpadesPhase;
  dealerIndex: number;
  currentSeatIndex: number;
  currentUserId: string | null;
  spadesBroken: boolean;
  leadSuit: string | null;
  trickNumber: number;
  targetScore: number;
  scores: number[];
  bags: number[];
  seats: SpadesSeat[];
  currentTrick: TrickPlay[];
  winningTeam: number | null;
  lastHand: TeamHandResult[] | null;
  youSeat: number | null;
}

export interface SpadesTableSummary {
  id: string;
  name: string;
  seatsTaken: number;
  humanCount: number;
  phase: string;
  targetScore: number;
}

export interface CreateSpadesTableRequest {
  name: string;
  vsComputer: boolean;
  targetScore: number;
  displayName: string;
}
