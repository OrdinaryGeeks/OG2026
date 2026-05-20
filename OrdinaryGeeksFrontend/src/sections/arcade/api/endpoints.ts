import { apiFetch } from './client';
import type {
  AdminAuditEntry,
  AdminPlayerSummary,
  AdminPromotionResult,
  CampaignChapterHistory,
  CampaignProgress,
  Envelope,
  EnvelopeSummary,
  FriendRow,
  GameSummary,
  GuildCreateRequest,
  GuildDetail,
  GuildSummary,
  KindIndexEntry,
  KindName,
  LeaderboardRow,
  LoginRequest,
  LoginResponse,
  MatchmakingProfile,
  MatchmakingQueueRequest,
  MatchmakingQueueResult,
  MatchmakingQueueStatus,
  MeResponse,
  PagedResult,
  PartyCreated,
  PartyDetail,
  PartyMember,
  PartySummary,
  QuestProgress,
  RoomConnection,
  RoomCreateRequest,
  RoomSummary,
} from '@arcade/types/api';

const V1 = '/api/arcade/v1';

// --- Auth ----------------------------------------------------------------

export const authApi = {
  login: (req: LoginRequest) =>
    apiFetch<LoginResponse>(`${V1}/auth/login`, { method: 'POST', body: req }),

  me: () => apiFetch<MeResponse>(`${V1}/auth/me`),

  logout: () => apiFetch<void>(`${V1}/auth/logout`, { method: 'POST' }),
};

// --- Schemas -------------------------------------------------------------

export const schemasApi = {
  envelope: () => apiFetch<unknown>(`${V1}/schemas/envelope`),
  kinds: () => apiFetch<KindIndexEntry[]>(`${V1}/schemas/kinds`),
  /** Returns a JSON Schema object for the given kind. */
  kind: (kind: KindName) => apiFetch<unknown>(`${V1}/schemas/kinds/${kind}`),
};

// --- Games ---------------------------------------------------------------

export const gamesApi = {
  list: (params: { mode?: string } = {}) => {
    const q = new URLSearchParams();
    if (params.mode) q.set('mode', params.mode);
    const suffix = q.toString() ? `?${q}` : '';
    return apiFetch<GameSummary[]>(`${V1}/games${suffix}`);
  },

  get: (slug: string) =>
    apiFetch<Envelope>(`${V1}/games/${encodeURIComponent(slug)}`),

  create: (envelope: Envelope) =>
    apiFetch<Envelope>(`${V1}/games`, { method: 'POST', body: envelope }),

  update: (slug: string, envelope: Envelope) =>
    apiFetch<Envelope>(`${V1}/games/${encodeURIComponent(slug)}`, {
      method: 'PUT',
      body: envelope,
    }),

  remove: (slug: string) =>
    apiFetch<void>(`${V1}/games/${encodeURIComponent(slug)}`, { method: 'DELETE' }),
};

// --- DataFiles -----------------------------------------------------------

export interface DataFileListParams {
  kind?: KindName;
  tag?: string[];
  q?: string;
  page?: number;
  pageSize?: number;
}

export const dataFilesApi = {
  list: (gameSlug: string, params: DataFileListParams = {}) => {
    const q = new URLSearchParams();
    if (params.kind) q.set('kind', params.kind);
    if (params.q) q.set('q', params.q);
    if (params.page) q.set('page', String(params.page));
    if (params.pageSize) q.set('pageSize', String(params.pageSize));
    if (params.tag) for (const t of params.tag) q.append('tag', t);
    const suffix = q.toString() ? `?${q}` : '';
    return apiFetch<PagedResult<EnvelopeSummary>>(
      `${V1}/games/${encodeURIComponent(gameSlug)}/datafiles${suffix}`,
    );
  },

  get: <TData = unknown>(gameSlug: string, kind: KindName, envelopeId: string) =>
    apiFetch<Envelope<TData>>(
      `${V1}/games/${encodeURIComponent(gameSlug)}/datafiles/${kind}/${encodeURIComponent(envelopeId)}`,
    ),

  create: <TData = unknown>(gameSlug: string, envelope: Envelope<TData>) =>
    apiFetch<Envelope<TData>>(
      `${V1}/games/${encodeURIComponent(gameSlug)}/datafiles`,
      { method: 'POST', body: envelope },
    ),

  update: <TData = unknown>(
    gameSlug: string,
    kind: KindName,
    envelopeId: string,
    envelope: Envelope<TData>,
  ) =>
    apiFetch<Envelope<TData>>(
      `${V1}/games/${encodeURIComponent(gameSlug)}/datafiles/${kind}/${encodeURIComponent(envelopeId)}`,
      { method: 'PUT', body: envelope },
    ),

  remove: (gameSlug: string, kind: KindName, envelopeId: string) =>
    apiFetch<void>(
      `${V1}/games/${encodeURIComponent(gameSlug)}/datafiles/${kind}/${encodeURIComponent(envelopeId)}`,
      { method: 'DELETE' },
    ),

  duplicate: <TData = unknown>(
    gameSlug: string,
    kind: KindName,
    envelopeId: string,
    newId?: string,
  ) => {
    const q = newId ? `?newId=${encodeURIComponent(newId)}` : '';
    return apiFetch<Envelope<TData>>(
      `${V1}/games/${encodeURIComponent(gameSlug)}/datafiles/${kind}/${encodeURIComponent(envelopeId)}/duplicate${q}`,
      { method: 'POST' },
    );
  },
};

// --- Admin ---------------------------------------------------------------

export interface AdminPlayerListParams {
  search?: string;
  /**
   * When true, the server filters to only `IsAdmin = true` profiles before
   * pagination. Setting this client-side after fetch would be wrong: the
   * filter would only apply to the current page, hiding admins on later
   * pages from view.
   */
  adminOnly?: boolean;
  /** 1–100. Defaults to 25 server-side. */
  take?: number;
  /** 0+. Defaults to 0. */
  skip?: number;
}

/**
 * Server-paged list response. <c>total</c> is the total row count matching
 * the active filter, so the UI can compute page count without guessing from
 * the size of the returned page.
 */
export interface AdminPagedList<T> {
  items: T[];
  total: number;
}

export const adminApi = {
  /** List/search admin-managed players. */
  listPlayers: (params: AdminPlayerListParams = {}) => {
    const q = new URLSearchParams();
    if (params.search) q.set('search', params.search);
    if (params.adminOnly) q.set('adminOnly', 'true');
    if (params.take !== undefined) q.set('take', String(params.take));
    if (params.skip !== undefined) q.set('skip', String(params.skip));
    const suffix = q.toString() ? `?${q}` : '';
    return apiFetch<AdminPagedList<AdminPlayerSummary>>(`${V1}/admin/players${suffix}`);
  },

  /** Grant admin status. Idempotent — already-admin returns same shape. */
  promote: (playerId: string) =>
    apiFetch<AdminPromotionResult>(
      `${V1}/admin/players/${encodeURIComponent(playerId)}/promote`,
      { method: 'POST' },
    ),

  /**
   * Revoke admin status. Server refuses to demote the last admin (returns 409
   * with a Conflict ProblemBody). Self-demotion is allowed when another admin
   * exists.
   */
  demote: (playerId: string) =>
    apiFetch<AdminPromotionResult>(
      `${V1}/admin/players/${encodeURIComponent(playerId)}/demote`,
      { method: 'POST' },
    ),

  /** List recent admin actions, optionally filtered to one target. */
  audit: (params: { targetId?: string; take?: number; skip?: number } = {}) => {
    const q = new URLSearchParams();
    if (params.targetId) q.set('targetId', params.targetId);
    if (params.take !== undefined) q.set('take', String(params.take));
    if (params.skip !== undefined) q.set('skip', String(params.skip));
    const suffix = q.toString() ? `?${q}` : '';
    return apiFetch<AdminPagedList<AdminAuditEntry>>(`${V1}/admin/audit${suffix}`);
  },
};

// --- Parties (PartyGroups) ----------------------------------------------

export const partiesApi = {
  /** List parties the caller belongs to. */
  list: () => apiFetch<PartySummary[]>(`${V1}/groups`),

  get: (id: string) =>
    apiFetch<PartyDetail>(`${V1}/groups/${encodeURIComponent(id)}`),

  create: (name: string | null) =>
    apiFetch<PartyCreated>(`${V1}/groups`, {
      method: 'POST',
      body: { name },
    }),

  /** Owner-only. The invitee is added directly (no acceptance step). */
  invite: (id: string, playerId: string) =>
    apiFetch<PartyMember>(
      `${V1}/groups/${encodeURIComponent(id)}/invite`,
      { method: 'POST', body: { playerId } },
    ),

  leave: (id: string) =>
    apiFetch<void>(`${V1}/groups/${encodeURIComponent(id)}/leave`, {
      method: 'POST',
    }),

  /** Owner-only. Soft-deletes the party + drops every membership. */
  disband: (id: string) =>
    apiFetch<void>(`${V1}/groups/${encodeURIComponent(id)}`, {
      method: 'DELETE',
    }),
};

// --- Friends -------------------------------------------------------------

export const friendsApi = {
  list: () => apiFetch<FriendRow[]>(`${V1}/friends`),

  /**
   * Send a friend request. Body key is `targetPlayerId` (matches the
   * controller's `FriendRequestBody`). If the other side already
   * requested, the server auto-accepts. All variants return 204.
   */
  request: (targetPlayerId: string) =>
    apiFetch<void>(`${V1}/friends/request`, {
      method: 'POST',
      body: { targetPlayerId },
    }),

  accept: (playerId: string) =>
    apiFetch<void>(
      `${V1}/friends/${encodeURIComponent(playerId)}/accept`,
      { method: 'POST' },
    ),

  decline: (playerId: string) =>
    apiFetch<void>(
      `${V1}/friends/${encodeURIComponent(playerId)}/decline`,
      { method: 'POST' },
    ),

  block: (playerId: string) =>
    apiFetch<void>(
      `${V1}/friends/${encodeURIComponent(playerId)}/block`,
      { method: 'POST' },
    ),

  /** Remove the friendship entirely (or cancel a pending request you sent). */
  remove: (playerId: string) =>
    apiFetch<void>(
      `${V1}/friends/${encodeURIComponent(playerId)}`,
      { method: 'DELETE' },
    ),
};

// --- Leaderboards ---------------------------------------------------------

export const leaderboardsApi = {
  /**
   * Read top scores on (gameId, key). Endpoint is AllowAnonymous so the
   * call works without a session — useful for embedding the table on
   * a public game page.
   */
  top: (
    gameId: string,
    key: string,
    params: { limit?: number; offset?: number } = {},
  ) => {
    const q = new URLSearchParams();
    if (params.limit !== undefined) q.set('limit', String(params.limit));
    if (params.offset !== undefined) q.set('offset', String(params.offset));
    const suffix = q.toString() ? `?${q}` : '';
    return apiFetch<LeaderboardRow[]>(
      `${V1}/leaderboards/${encodeURIComponent(gameId)}/${encodeURIComponent(key)}${suffix}`,
    );
  },
};

// --- Guilds --------------------------------------------------------------

export const guildsApi = {
  /** List/search guilds. Endpoint is AllowAnonymous; q matches against name with LIKE. */
  list: (q?: string) => {
    const qs = q ? `?q=${encodeURIComponent(q)}` : '';
    return apiFetch<GuildSummary[]>(`${V1}/guilds${qs}`);
  },

  get: (id: string) => apiFetch<GuildDetail>(`${V1}/guilds/${encodeURIComponent(id)}`),

  create: (body: GuildCreateRequest) =>
    apiFetch<GuildDetail>(`${V1}/guilds`, { method: 'POST', body }),

  join: (id: string) =>
    apiFetch<void>(`${V1}/guilds/${encodeURIComponent(id)}/join`, { method: 'POST' }),

  leave: (id: string) =>
    apiFetch<void>(`${V1}/guilds/${encodeURIComponent(id)}/leave`, { method: 'POST' }),

  promote: (id: string, playerId: string) =>
    apiFetch<void>(
      `${V1}/guilds/${encodeURIComponent(id)}/members/${encodeURIComponent(playerId)}/promote`,
      { method: 'POST' },
    ),

  demote: (id: string, playerId: string) =>
    apiFetch<void>(
      `${V1}/guilds/${encodeURIComponent(id)}/members/${encodeURIComponent(playerId)}/demote`,
      { method: 'POST' },
    ),

  kick: (id: string, playerId: string) =>
    apiFetch<void>(
      `${V1}/guilds/${encodeURIComponent(id)}/members/${encodeURIComponent(playerId)}/kick`,
      { method: 'POST' },
    ),
};

// --- Rooms ---------------------------------------------------------------

export const roomsApi = {
  /** Open rooms, optionally filtered to one game slug. */
  list: (params: { gameId?: string; state?: string } = {}) => {
    const q = new URLSearchParams();
    if (params.gameId) q.set('gameId', params.gameId);
    if (params.state) q.set('state', params.state);
    const suffix = q.toString() ? `?${q}` : '';
    return apiFetch<RoomSummary[]>(`${V1}/rooms${suffix}`);
  },

  get: (id: string) => apiFetch<RoomSummary>(`${V1}/rooms/${encodeURIComponent(id)}`),

  /** Returns a RoomConnection (ws URL + short-lived hub token). */
  create: (body: RoomCreateRequest) =>
    apiFetch<RoomConnection>(`${V1}/rooms`, { method: 'POST', body }),

  join: (id: string) =>
    apiFetch<RoomConnection>(`${V1}/rooms/${encodeURIComponent(id)}/join`, {
      method: 'POST',
    }),

  leave: (id: string) =>
    apiFetch<void>(`${V1}/rooms/${encodeURIComponent(id)}/leave`, { method: 'POST' }),
};

// --- Matchmaking ---------------------------------------------------------

export const matchmakingApi = {
  /** Submit to the queue. Returns 202 with the queueEntryId; poll status with it. */
  queue: (body: MatchmakingQueueRequest) =>
    apiFetch<MatchmakingQueueResult>(`${V1}/matchmaking/queue`, {
      method: 'POST',
      body,
    }),

  status: (queueEntryId: string) =>
    apiFetch<MatchmakingQueueStatus>(
      `${V1}/matchmaking/queue/${encodeURIComponent(queueEntryId)}`,
    ),

  cancel: (queueEntryId: string) =>
    apiFetch<void>(
      `${V1}/matchmaking/queue/${encodeURIComponent(queueEntryId)}`,
      { method: 'DELETE' },
    ),

  /**
   * The caller's ranked profile for one game — Elo, the bucket the matcher
   * would place them in, and whether they're "placed" (have a real
   * LeaderboardEntry vs. getting the default).
   */
  profile: (gameId: string) =>
    apiFetch<MatchmakingProfile>(
      `${V1}/matchmaking/profile?gameId=${encodeURIComponent(gameId)}`,
    ),
};

// --- Campaign progress ---------------------------------------------------

export const campaignsApi = {
  /** List the caller's current campaigns for a game (Guid). */
  list: (gameId: string, roomId?: string) => {
    const q = new URLSearchParams();
    q.set('gameId', gameId);
    if (roomId) q.set('roomId', roomId);
    return apiFetch<CampaignProgress[]>(`${V1}/campaigns/progress?${q}`);
  },

  /** Full chapter history for one campaign. */
  get: (campaignId: string, gameId: string, roomId?: string) => {
    const q = new URLSearchParams();
    q.set('gameId', gameId);
    if (roomId) q.set('roomId', roomId);
    return apiFetch<CampaignChapterHistory>(
      `${V1}/campaigns/progress/${encodeURIComponent(campaignId)}?${q}`,
    );
  },

  start: (gameId: string, campaignId: string, roomId?: string) =>
    apiFetch<CampaignProgress>(`${V1}/campaigns/progress/start`, {
      method: 'POST',
      body: { gameId, campaignId, roomId: roomId ?? null },
    }),

  /** Mark the player's latest chapter as seen. */
  acknowledge: (campaignId: string, gameId: string, roomId?: string) => {
    const q = new URLSearchParams();
    q.set('gameId', gameId);
    if (roomId) q.set('roomId', roomId);
    return apiFetch<CampaignProgress>(
      `${V1}/campaigns/progress/${encodeURIComponent(campaignId)}/acknowledge?${q}`,
      { method: 'POST' },
    );
  },

  abandon: (campaignId: string, gameId: string, roomId?: string) => {
    const q = new URLSearchParams();
    q.set('gameId', gameId);
    if (roomId) q.set('roomId', roomId);
    return apiFetch<void>(
      `${V1}/campaigns/progress/${encodeURIComponent(campaignId)}?${q}`,
      { method: 'DELETE' },
    );
  },
};

// --- Quest progress ------------------------------------------------------

export const questsApi = {
  list: (gameId: string, roomId?: string) => {
    const q = new URLSearchParams();
    q.set('gameId', gameId);
    if (roomId) q.set('roomId', roomId);
    return apiFetch<QuestProgress[]>(`${V1}/quests/progress?${q}`);
  },

  get: (questId: string, gameId: string, roomId?: string) => {
    const q = new URLSearchParams();
    q.set('gameId', gameId);
    if (roomId) q.set('roomId', roomId);
    return apiFetch<QuestProgress>(
      `${V1}/quests/progress/${encodeURIComponent(questId)}?${q}`,
    );
  },

  start: (gameId: string, questId: string, roomId?: string) =>
    apiFetch<QuestProgress>(`${V1}/quests/progress/start`, {
      method: 'POST',
      body: { gameId, questId, roomId: roomId ?? null },
    }),

  abandon: (questId: string, gameId: string, roomId?: string) => {
    const q = new URLSearchParams();
    q.set('gameId', gameId);
    if (roomId) q.set('roomId', roomId);
    return apiFetch<void>(
      `${V1}/quests/progress/${encodeURIComponent(questId)}?${q}`,
      { method: 'DELETE' },
    );
  },
};
