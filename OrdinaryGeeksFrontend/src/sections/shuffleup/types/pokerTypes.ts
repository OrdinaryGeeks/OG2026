// Wire types mirroring OrdinaryGeeks.ShuffleUp.Dtos Poker records (camelCase).

export type PokerVariant = 'Holdem' | 'FiveCardDraw';
export type BettingStructure = 'NoLimit' | 'Limit';
export type ChipModel = 'WalletBuyIn' | 'FixedStack';
export type PokerPhase =
  | 'WaitingForPlayers' | 'Betting' | 'Drawing' | 'Showdown' | 'HandComplete' | 'GameOver';

export interface PokerLegalActions {
  canFold: boolean;
  canCheck: boolean;
  canCall: boolean;
  canBet: boolean;
  canRaise: boolean;
  callAmount: number;
  minRaiseTo: number;
  maxRaiseTo: number;
}

export interface PokerSeat {
  index: number;
  occupied: boolean;
  userId: string | null;
  displayName: string;
  isBot: boolean;
  stack: number;
  committedThisRound: number;
  folded: boolean;
  allIn: boolean;
  inHand: boolean;
  isButton: boolean;
  cardCount: number;
  cards: string[] | null;     // your own cards, or revealed cards at showdown
  handLabel: string | null;   // populated at showdown
}

export interface PokerSeatResult {
  seat: number;
  netChips: number;
  won: boolean;
  showedDown: boolean;
  handLabel: string | null;
  revealedCards: string[] | null;
}

export interface PokerHandSummary {
  board: string[];
  seats: PokerSeatResult[];
  pot: number;
}

export interface PokerState {
  id: string;
  name: string;
  variant: PokerVariant;
  structure: BettingStructure;
  chipModel: ChipModel;
  phase: PokerPhase;
  streetLabel: string;
  buttonIndex: number;
  currentSeatIndex: number;
  currentUserId: string | null;
  smallBlind: number;
  bigBlind: number;
  buyIn: number;
  currentBet: number;
  pot: number;
  board: string[];
  seats: PokerSeat[];
  toCall: number;
  drawDiscardMax: number;
  yourActions: PokerLegalActions | null;
  youSeat: number | null;
  winningSeatIndex: number | null;
  lastHand: PokerHandSummary | null;
}

export interface PokerTableSummary {
  id: string;
  name: string;
  variant: PokerVariant;
  structure: BettingStructure;
  chipModel: ChipModel;
  seatsTaken: number;
  maxSeats: number;
  humanCount: number;
  phase: string;
  smallBlind: number;
  bigBlind: number;
  buyIn: number;
}

export interface CreatePokerTableRequest {
  name?: string;
  variant: PokerVariant;
  structure: BettingStructure;
  chipModel: ChipModel;
  vsComputer: boolean;
  botCount: number;
  maxSeats: number;
  smallBlind: number;
  bigBlind: number;
  buyIn: number;
  displayName: string;
}
