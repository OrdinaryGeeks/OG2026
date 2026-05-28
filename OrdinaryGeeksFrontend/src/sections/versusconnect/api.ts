import { api } from '@/api/client';

export type GameType =
  | 'Other'
  | 'Basketball'
  | 'Volleyball'
  | 'Soccer'
  | 'Tennis'
  | 'Pickleball'
  | 'Golf'
  | 'CardGame'
  | 'BoardGame'
  | 'Videogame'
  | 'TabletopRpg';

export type EventMode = 'With' | 'Against' | 'Either';
export type EventStatus = 'Scheduled' | 'Cancelled' | 'Completed';
export type SignupStatus = 'Going' | 'Maybe' | 'Waitlist' | 'NoShow' | 'Attended' | 'Withdrew';
export type FriendshipStatus = 'Pending' | 'Accepted' | 'Blocked' | 'Declined';

// The backend returns enums as their numeric byte by default with
// `[JsonStringEnumConverter]` *not* registered globally, so the API ships
// numbers on the wire. We keep types here strongly typed for the editor
// experience and convert at the boundary.
export const GAME_TYPE_VALUES: Record<number, GameType> = {
  0: 'Other',
  1: 'Basketball',
  2: 'Volleyball',
  3: 'Soccer',
  4: 'Tennis',
  5: 'Pickleball',
  6: 'Golf',
  10: 'CardGame',
  11: 'BoardGame',
  20: 'Videogame',
  21: 'TabletopRpg',
};
export const GAME_TYPE_LABEL: Record<GameType, string> = {
  Other: 'Other',
  Basketball: 'Basketball',
  Volleyball: 'Volleyball',
  Soccer: 'Soccer',
  Tennis: 'Tennis',
  Pickleball: 'Pickleball',
  Golf: 'Golf',
  CardGame: 'Card game',
  BoardGame: 'Board game',
  Videogame: 'Video game',
  TabletopRpg: 'Tabletop RPG',
};
export const GAME_TYPE_TO_NUM: Record<GameType, number> = Object.entries(GAME_TYPE_VALUES).reduce<Record<GameType, number>>(
  (acc, [k, v]) => {
    acc[v] = Number(k);
    return acc;
  },
  {} as Record<GameType, number>,
);

export const EVENT_MODE_VALUES: Record<number, EventMode> = { 0: 'With', 1: 'Against', 2: 'Either' };
export const EVENT_MODE_TO_NUM: Record<EventMode, number> = { With: 0, Against: 1, Either: 2 };
export const SIGNUP_STATUS_VALUES: Record<number, SignupStatus> = {
  0: 'Going',
  1: 'Maybe',
  2: 'Waitlist',
  10: 'NoShow',
  11: 'Attended',
  20: 'Withdrew',
};
export const EVENT_STATUS_VALUES: Record<number, EventStatus> = { 0: 'Scheduled', 1: 'Cancelled', 2: 'Completed' };

export interface PlayerProfile {
  userId: string;
  displayName: string;
  bio?: string | null;
  avatarUrl?: string | null;
  homeLatitude?: number | null;
  homeLongitude?: number | null;
  avgReliability: number;
  avgFun: number;
  ratingCount: number;
  eventsHosted: number;
  eventsAttended: number;
}

export interface EventSummary {
  eventId: number;
  title: string;
  gameType: GameType;
  gameLabel?: string | null;
  mode: EventMode;
  startsAt: string;
  endsAt?: string | null;
  latitude: number;
  longitude: number;
  venueName?: string | null;
  address?: string | null;
  distanceKm: number;
  maxPlayers?: number | null;
  goingCount: number;
  waitlistCount: number;
  status: EventStatus;
  hostUserId: string;
  hostDisplayName: string;
  hostAvatarUrl?: string | null;
}

export interface Signup {
  eventSignupId: number;
  userId: string;
  displayName: string;
  avatarUrl?: string | null;
  status: SignupStatus;
  note?: string | null;
  joinedAt: string;
}

export interface EventDetail {
  summary: EventSummary;
  description?: string | null;
  signups: Signup[];
  mySignupStatus?: SignupStatus | null;
  iCanRate: boolean;
  myEventRating?: number | null;
}

export interface Friend {
  friendshipId: number;
  userId: string;
  displayName: string;
  avatarUrl?: string | null;
  status: FriendshipStatus;
  theyRequested: boolean;
  createdAt: string;
  respondedAt?: string | null;
}

// The .NET API serialises enums as numbers — normalise on the way in so
// every page works with the friendly string form.
function decodeSummary(raw: Record<string, unknown>): EventSummary {
  return {
    ...(raw as unknown as EventSummary),
    gameType: GAME_TYPE_VALUES[raw.gameType as number] ?? 'Other',
    mode: EVENT_MODE_VALUES[raw.mode as number] ?? 'Either',
    status: EVENT_STATUS_VALUES[raw.status as number] ?? 'Scheduled',
  };
}
function decodeSignup(raw: Record<string, unknown>): Signup {
  return { ...(raw as unknown as Signup), status: SIGNUP_STATUS_VALUES[raw.status as number] ?? 'Going' };
}
function decodeDetail(raw: Record<string, unknown>): EventDetail {
  const summary = decodeSummary(raw.summary as Record<string, unknown>);
  const signups = ((raw.signups as Record<string, unknown>[]) ?? []).map(decodeSignup);
  const mySignupStatus =
    raw.mySignupStatus == null
      ? null
      : SIGNUP_STATUS_VALUES[raw.mySignupStatus as number] ?? null;
  return {
    summary,
    description: raw.description as string | null | undefined,
    signups,
    mySignupStatus,
    iCanRate: Boolean(raw.iCanRate),
    myEventRating: raw.myEventRating as number | null | undefined,
  };
}

export const vcApi = {
  getMe: () => api.get<PlayerProfile>('/api/versusconnect/profile/me').then((r) => r.data),
  updateMe: (body: { displayName: string; bio?: string | null; homeLatitude?: number | null; homeLongitude?: number | null }) =>
    api.put<PlayerProfile>('/api/versusconnect/profile/me', body).then((r) => r.data),
  setAvatar: (objectKey: string) =>
    api.put<PlayerProfile>('/api/versusconnect/profile/me/avatar', { objectKey }).then((r) => r.data),
  getProfile: (userId: string) =>
    api.get<PlayerProfile>(`/api/versusconnect/profile/${userId}`).then((r) => r.data),

  requestAvatarUploadUrl: (contentType: string, extension?: string) =>
    api
      .post<{
        objectKey: string;
        uploadUrl: string;
        uploadMethod: string;
        publicUrl: string;
        expiresAt: string;
      }>('/api/versusconnect/avatars/upload-url', { contentType, extension })
      .then((r) => r.data),

  nearby: (params: { latitude: number; longitude: number; radiusKm?: number; days?: number; gameType?: number }) =>
    api
      .get<Record<string, unknown>[]>('/api/versusconnect/events/nearby', { params })
      .then((r) => r.data.map(decodeSummary)),
  mine: () =>
    api
      .get<Record<string, unknown>[]>('/api/versusconnect/events/mine')
      .then((r) => r.data.map(decodeSummary)),
  getEvent: (id: number) =>
    api
      .get<Record<string, unknown>>(`/api/versusconnect/events/${id}`)
      .then((r) => decodeDetail(r.data)),
  createEvent: (body: {
    title: string;
    description?: string | null;
    gameType: number;
    gameLabel?: string | null;
    mode: number;
    venueName?: string | null;
    address?: string | null;
    latitude: number;
    longitude: number;
    startsAt: string;
    endsAt?: string | null;
    maxPlayers?: number | null;
    maxSignups?: number | null;
  }) =>
    api
      .post<Record<string, unknown>>('/api/versusconnect/events', body)
      .then((r) => decodeDetail(r.data)),
  cancelEvent: (id: number) =>
    api.post<void>(`/api/versusconnect/events/${id}/cancel`).then((r) => r.data),

  joinEvent: (eventId: number, status: number, note?: string | null) =>
    api
      .post<Signup>(`/api/versusconnect/events/${eventId}/signups`, { status, note })
      .then((r) => r.data),
  withdrawEvent: (eventId: number) =>
    api.delete<void>(`/api/versusconnect/events/${eventId}/signups`).then((r) => r.data),
  markAttendance: (eventId: number, signupId: number, attended: boolean) =>
    api
      .post<void>(`/api/versusconnect/events/${eventId}/signups/${signupId}/attendance`, { attended })
      .then((r) => r.data),

  rateEvent: (eventId: number, stars: number, comment?: string | null) =>
    api.post<void>(`/api/versusconnect/ratings/events/${eventId}`, { stars, comment }).then((r) => r.data),
  ratePlayer: (eventId: number, ratedUserId: string, reliability: number, fun: number, comment?: string | null) =>
    api
      .post<void>(`/api/versusconnect/ratings/events/${eventId}/players`, {
        ratedUserId,
        reliability,
        fun,
        comment,
      })
      .then((r) => r.data),

  geocode: (q: string, limit = 5) =>
    api
      .get<{ displayName: string; latitude: number; longitude: number }[]>(
        '/api/versusconnect/geocode',
        { params: { q, limit } },
      )
      .then((r) => r.data),

  listFriends: () => api.get<Friend[]>('/api/versusconnect/friends').then((r) => r.data),
  requestFriend: (addresseeUserId: string) =>
    api.post<Friend>('/api/versusconnect/friends/request', { addresseeUserId }).then((r) => r.data),
  acceptFriend: (id: number) =>
    api.post<void>(`/api/versusconnect/friends/${id}/accept`).then((r) => r.data),
  declineFriend: (id: number) =>
    api.post<void>(`/api/versusconnect/friends/${id}/decline`).then((r) => r.data),
  removeFriend: (id: number) =>
    api.delete<void>(`/api/versusconnect/friends/${id}`).then((r) => r.data),
};
