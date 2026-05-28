import { create } from 'zustand';
import * as api from '../api/client';
import type {
  KnowledgeEntry, CookSession, CookingMethod, KnowledgeSource,
  CreateKnowledgeRequest, UpdateKnowledgeRequest,
  StartCookSessionRequest, UpdateCookSessionRequest, EndCookSessionRequest,
} from '../types/models';

/**
 * GrillCook store. Server is the source of truth — this is a thin cache with
 * explicit refresh calls. CRUD methods do optimistic updates where it's
 * cheap to undo (delete, update) and pessimistic where the server assigns
 * an id (create, start session).
 *
 * No localStorage persistence — the source of truth lives on the server, so
 * a stale cached list across sessions would be confusing. We re-fetch on
 * page mount.
 */

export type AsyncStatus = 'idle' | 'loading' | 'success' | 'error';

interface State {
  // ── Knowledge ──
  entries: KnowledgeEntry[];
  entriesStatus: AsyncStatus;
  entriesError: string | null;

  // ── Sessions ──
  sessions: CookSession[];
  sessionsStatus: AsyncStatus;
  sessionsError: string | null;

  // ── Filters (knowledge browser) ──
  filterFood:   string;
  filterMethod: CookingMethod | 'all';
  filterSource: KnowledgeSource | 'all';

  // ── Actions ──
  setFilterFood:   (s: string) => void;
  setFilterMethod: (m: CookingMethod | 'all') => void;
  setFilterSource: (s: KnowledgeSource | 'all') => void;

  refreshEntries:  () => Promise<void>;
  refreshSessions: () => Promise<void>;

  addEntry:    (req: CreateKnowledgeRequest) => Promise<KnowledgeEntry>;
  updateEntry: (id: string, req: UpdateKnowledgeRequest) => Promise<KnowledgeEntry>;
  removeEntry: (id: string) => Promise<void>;

  startSession:  (req: StartCookSessionRequest) => Promise<CookSession>;
  patchSession:  (id: string, req: UpdateCookSessionRequest) => Promise<CookSession>;
  endSession:    (id: string, req: EndCookSessionRequest)   => Promise<CookSession>;
  removeSession: (id: string) => Promise<void>;
}

function errMsg(err: unknown): string {
  const e = err as { response?: { status?: number; data?: { error?: string } }; message?: string };
  if (e?.response?.status === 401) return 'Sign-in expired. Please log in again.';
  if (e?.response?.status === 403) return 'You can only edit your own cards.';
  if (e?.response?.data?.error) return e.response.data.error;
  if (e?.message) return e.message;
  return 'Unknown error.';
}

export const useGrillCookStore = create<State>((set, get) => ({
  entries: [],
  entriesStatus: 'idle',
  entriesError: null,

  sessions: [],
  sessionsStatus: 'idle',
  sessionsError: null,

  filterFood:   '',
  filterMethod: 'all',
  filterSource: 'all',

  setFilterFood:   (s) => set({ filterFood: s }),
  setFilterMethod: (m) => set({ filterMethod: m }),
  setFilterSource: (s) => set({ filterSource: s }),

  refreshEntries: async () => {
    set({ entriesStatus: 'loading', entriesError: null });
    try {
      // Filters are local — fetch all visible cards once, filter client-side.
      // 500-row cap on the server is fine for the curated-plus-personal scale.
      const rows = await api.listKnowledge();
      set({ entries: rows, entriesStatus: 'success' });
    } catch (err) {
      set({ entriesStatus: 'error', entriesError: errMsg(err) });
    }
  },

  refreshSessions: async () => {
    set({ sessionsStatus: 'loading', sessionsError: null });
    try {
      const rows = await api.listSessions({ limit: 100 });
      set({ sessions: rows, sessionsStatus: 'success' });
    } catch (err) {
      set({ sessionsStatus: 'error', sessionsError: errMsg(err) });
    }
  },

  addEntry: async (req) => {
    const created = await api.createKnowledge(req);
    set(s => ({ entries: [...s.entries, created] }));
    return created;
  },

  updateEntry: async (id, req) => {
    const updated = await api.updateKnowledge(id, req);
    set(s => ({ entries: s.entries.map(e => e.id === id ? updated : e) }));
    return updated;
  },

  removeEntry: async (id) => {
    // Optimistic — remove first, restore on failure.
    const prev = get().entries;
    set({ entries: prev.filter(e => e.id !== id) });
    try {
      await api.deleteKnowledge(id);
    } catch (err) {
      set({ entries: prev, entriesError: errMsg(err) });
      throw err;
    }
  },

  startSession: async (req) => {
    const created = await api.startSession(req);
    set(s => ({ sessions: [created, ...s.sessions] }));
    return created;
  },

  patchSession: async (id, req) => {
    const updated = await api.patchSession(id, req);
    set(s => ({ sessions: s.sessions.map(x => x.id === id ? updated : x) }));
    return updated;
  },

  endSession: async (id, req) => {
    const ended = await api.endSession(id, req);
    set(s => ({ sessions: s.sessions.map(x => x.id === id ? ended : x) }));
    return ended;
  },

  removeSession: async (id) => {
    const prev = get().sessions;
    set({ sessions: prev.filter(s => s.id !== id) });
    try {
      await api.deleteSession(id);
    } catch (err) {
      set({ sessions: prev, sessionsError: errMsg(err) });
      throw err;
    }
  },
}));

// ── Selectors ────────────────────────────────────────────────────────────

/** Apply the current filters and return entries in stable display order. */
export function selectFilteredEntries(s: State): KnowledgeEntry[] {
  const food = s.filterFood.trim().toLowerCase();
  const method = s.filterMethod;
  const source = s.filterSource;
  return s.entries
    .filter(e => !food || e.food.toLowerCase().includes(food)
                       || (e.cut?.toLowerCase().includes(food) ?? false))
    .filter(e => method === 'all' || e.method === method)
    .filter(e => source === 'all' || e.source === source)
    .sort((a, b) =>
      a.food.localeCompare(b.food) ||
      a.method.localeCompare(b.method) ||
      (a.cut ?? '').localeCompare(b.cut ?? '')
    );
}

export const selectActiveSessions = (s: State) => s.sessions.filter(x => x.endedAt === null);
export const selectCompletedSessions = (s: State) => s.sessions.filter(x => x.endedAt !== null);
