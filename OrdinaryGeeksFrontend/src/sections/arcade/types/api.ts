// Mirrors the contracts in /contracts. Keep these in sync with the JSON Schemas.
// In a future pass we can codegen these from the schemas to remove the duplication.

/** The envelope wrapping every editable data file. Mirrors envelope.schema.json. */
export interface Envelope<TData = unknown> {
  $schema: 'arcadeforge.v1';
  kind: KindName;
  id: string;
  version: number;
  /** Slug of the parent game; null for cross-game envelopes. */
  gameId: string | null;
  name?: string | null;
  tags?: string[];
  data: TData;
  createdAt?: string;
  updatedAt?: string;
}

/** All 24 envelope kinds. Update this if envelope.schema.json's enum changes. */
export type KindName =
  | 'ArmorType'
  | 'BonusDefinition'
  | 'BuildingDefinition'
  | 'CampaignDefinition'
  | 'ChallengeDefinition'
  | 'ClassDefinition'
  | 'DamageType'
  | 'DescriptionTemplate'
  | 'DialogueTree'
  | 'EntityDefinition'
  | 'GameManifest'
  | 'HudDefinition'
  | 'InputProfile'
  | 'ItemDefinition'
  | 'LevelCurve'
  | 'LootTable'
  | 'MapDefinition'
  | 'PlacementDefinition'
  | 'PointOfInterest'
  | 'QuestDefinition'
  | 'RandomRangeDefinition'
  | 'ScalingRubric'
  | 'SkillDefinition'
  | 'StatDefinition';

export interface EnvelopeSummary {
  id: string;            // GUID PK
  kind: KindName;
  envelopeId: string;    // The envelope's logical id (slug)
  name: string | null;
  version: number;
  tags: string[] | null;
  createdAt: string;
  updatedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

export interface GameSummary {
  id: string;
  slug: string;
  displayName: string;
  supportedModes: string[];
  hasCampaign?: boolean;
  campaignSupportsMultiplayer?: boolean;
  minPlayers?: number;
  maxPlayers?: number;
}

export interface KindIndexEntry {
  kind: KindName;
  schemaUrl: string;
}

// --- Auth ----------------------------------------------------------------

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  playerId: string;
  isAdmin: boolean;
}

export interface MeResponse {
  playerId: string;
  displayName: string;
  isAdmin: boolean;
  avatarRef: string | null;
}

// --- Errors --------------------------------------------------------------

/** Matches the backend's ProblemBody. */
export interface ProblemBody {
  error: {
    code: 'validation_failed' | 'not_found' | 'conflict' | 'forbidden' | 'unauthorized' | 'internal';
    message: string;
    details?: Array<{ path: string; message: string }>;
  };
}

// --- Admin ---------------------------------------------------------------

export interface AdminPlayerSummary {
  id: string;
  displayName: string;
  email: string | null;
  isAdmin: boolean;
  createdAt: string;
}

export interface AdminPromotionResult {
  playerId: string;
  displayName: string;
  isAdmin: boolean;
}

export interface AdminAuditEntry {
  id: string;
  actorId: string;
  actorDisplayName: string;
  targetId: string;
  targetDisplayName: string;
  action: string;
  at: string;
  reason: string | null;
}

// --- Parties (PartyGroups) ------------------------------------------------

/** Returned by GET /groups (the caller's parties). */
export interface PartySummary {
  id: string;
  name: string | null;
  ownerId: string;
  createdAt: string;
  joinedAt: string;
}

/** Returned by POST /groups (just the bare-bones create response). */
export interface PartyCreated {
  id: string;
  name: string | null;
  ownerId: string;
}

export interface PartyMember {
  id: string;
  displayName: string;
  avatarRef: string | null;
  joinedAt: string;
}

/** Returned by GET /groups/{id}. */
export interface PartyDetail {
  id: string;
  name: string | null;
  ownerId: string;
  createdAt: string;
  members: PartyMember[];
}

// --- Friends --------------------------------------------------------------

/** Caller-relative status from the backend's CallerRelativeStatus helper. */
export type FriendStatus =
  | 'accepted'
  | 'pending-incoming'
  | 'pending-outgoing'
  | 'blocked-by-me'
  | 'blocked-by-them';

/** Returned by GET /friends — one row per friendship the caller is in. */
export interface FriendRow {
  /** The other player's GUID. */
  playerId: string;
  displayName: string;
  status: FriendStatus;
  updatedAt: string;
}

// --- Leaderboards --------------------------------------------------------

/** One row in a leaderboard ranking response. */
export interface LeaderboardRow {
  rank: number;
  playerId: string;
  displayName: string;
  score: number;
  eloRating: number | null;
  submittedAt: string;
}

// --- Guilds --------------------------------------------------------------

export type GuildRole = 'leader' | 'officer' | 'member';

export interface GuildSummary {
  id: string;
  name: string;
  tag: string | null;
  memberCount: number;
  createdAt: string;
}

export interface GuildMember {
  playerId: string;
  displayName: string;
  role: GuildRole;
  joinedAt: string;
}

export interface GuildDetail {
  id: string;
  name: string;
  tag: string | null;
  description: string | null;
  leaderId: string;
  createdAt: string;
  members: GuildMember[];
}

export interface GuildCreateRequest {
  name: string;
  tag?: string | null;
  description?: string | null;
}

// --- Rooms ---------------------------------------------------------------

/** One row in the open-rooms list. `gameId` is the game's slug, NOT a Guid (server convention). */
export interface RoomSummary {
  id: string;
  gameId: string;
  mode: string;
  playersCount: number;
  maxPlayers: number;
  isRanked: boolean;
  createdAt: string;
}

export interface RoomConnection {
  id: string;
  wsUrl: string;
  hubToken: string;
  tokenExpiresAt: string;
}

export interface RoomCreateRequest {
  gameId: string;     // game slug
  mode: string;
  maxPlayers?: number;
  isRanked?: boolean;
}

// --- Matchmaking ---------------------------------------------------------

export interface MatchmakingQueueRequest {
  gameId: string;     // Guid (matches MatchmakingQueueEntry.GameId)
  mode: string;
  ranked: boolean;
  /**
   * Optional. When set, the caller must be the party owner; the server
   * queues one entry per current party member with this id and the
   * matcher keeps them together (one room or none).
   */
  partyId?: string | null;
}

/** 202 response to POST /matchmaking/queue. */
export interface MatchmakingQueueResult {
  queueEntryId: string;
}

export type MatchmakingStatus = 'queued' | 'assigned' | 'expired';

export interface MatchmakingQueueStatus {
  status: MatchmakingStatus;
  roomId: string | null;
}

/** Ranked profile for one game — drives the "your skill bracket" UI before queueing. */
export interface MatchmakingProfile {
  playerId: string;
  gameId: string;
  elo: number;
  /** True when the player has a real LeaderboardEntry; false means default. */
  placed: boolean;
  bucket: number;
  bucketSize: number;
  startingElo: number;
  lastUpdated: string | null;
}

// --- Campaign progress ---------------------------------------------------

export interface CampaignProgress {
  id: string;
  campaignId: string;
  chapterId: string;
  roomId: string | null;
  seenByPlayer: boolean;
  completedAt: string | null;
  updatedAt: string;
}

export interface CampaignChapterHistory {
  campaignId: string;
  chapters: CampaignProgress[];
}

// --- Quest progress ------------------------------------------------------

export interface QuestProgress {
  id: string;
  questId: string;
  roomId: string | null;
  startedAt: string;
  completedAt: string | null;
  updatedAt: string;
  /** Free-form payload — exact shape varies by quest definition. */
  steps: unknown;
}
