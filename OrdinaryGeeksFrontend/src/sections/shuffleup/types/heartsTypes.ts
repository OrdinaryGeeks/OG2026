// Wire types mirroring OrdinaryGeeks.ShuffleUp.Dtos Hearts records (camelCase).

export type HeartsPhase =
  | 'WaitingForPlayers' | 'Passing' | 'Playing' | 'HandComplete' | 'GameOver';

export interface HeartsSeat {
  index: number;
  occupied: boolean;
  userId: string | null;
  displayName: string;
  isBot: boolean;
  score: number;
  handPoints: number;
  cardCount: number;
  hasPassed: boolean;
  hand: string[] | null;
  legalCards: string[] | null;
}

export interface TrickPlay {
  seat: number;
  card: string;
}

export interface HeartsSeatResult {
  seat: number;
  pointsTaken: number;
  delta: number;
}

export interface HeartsHandSummary {
  seats: HeartsSeatResult[];
  moonSeat: number | null;
}

export interface HeartsState {
  id: string;
  name: string;
  phase: HeartsPhase;
  passDirection: string;
  handNumber: number;
  currentSeatIndex: number;
  currentUserId: string | null;
  heartsBroken: boolean;
  leadSuit: string | null;
  trickNumber: number;
  targetScore: number;
  seats: HeartsSeat[];
  currentTrick: TrickPlay[];
  winningSeat: number | null;
  lastHand: HeartsHandSummary | null;
  youSeat: number | null;
}

export interface HeartsTableSummary {
  id: string;
  name: string;
  seatsTaken: number;
  humanCount: number;
  phase: string;
  targetScore: number;
}

export interface CreateHeartsTableRequest {
  name: string;
  vsComputer: boolean;
  targetScore: number;
  displayName: string;
}
