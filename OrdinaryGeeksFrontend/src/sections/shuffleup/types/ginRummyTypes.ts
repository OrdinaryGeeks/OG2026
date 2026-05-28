// Wire types mirroring OrdinaryGeeks.ShuffleUp.Dtos Gin Rummy records (camelCase).

export type GinPhase =
  | 'WaitingForPlayers' | 'UpcardDecision' | 'Playing' | 'RoundComplete' | 'GameOver';

export type GinScoringMode = 'SingleHand' | 'Match';

export interface GinSeat {
  index: number;
  occupied: boolean;
  userId: string | null;
  displayName: string;
  isBot: boolean;
  score: number;
  roundsWon: number;
  cardCount: number;
  hasDrawn: boolean;
  hand: string[] | null;
}

export interface GinSeatResult {
  seat: number;
  deadwood: number;
  delta: number;
  melds: string[][];
  deadwoodCards: string[];
}

export interface GinRoundSummary {
  knockerSeat: number | null;
  winnerSeat: number | null;
  gin: boolean;
  undercut: boolean;
  wash: boolean;
  points: number;
  seats: GinSeatResult[];
}

export interface GinState {
  id: string;
  name: string;
  phase: GinPhase;
  scoringMode: GinScoringMode;
  roundNumber: number;
  dealerIndex: number;
  currentSeatIndex: number;
  currentUserId: string | null;
  stockCount: number;
  discardTop: string | null;
  targetScore: number;
  seats: GinSeat[];
  winningSeat: number | null;
  lastRound: GinRoundSummary | null;
  youSeat: number | null;
  yourMelds: string[][] | null;
  yourDeadwood: string[] | null;
  yourDeadwoodValue: number | null;
  canKnock: boolean;
}

export interface GinTableSummary {
  id: string;
  name: string;
  seatsTaken: number;
  humanCount: number;
  phase: string;
  scoringMode: GinScoringMode;
  targetScore: number;
}

export interface CreateGinTableRequest {
  name: string;
  vsComputer: boolean;
  scoringMode: GinScoringMode;
  targetScore: number;
  displayName: string;
}
