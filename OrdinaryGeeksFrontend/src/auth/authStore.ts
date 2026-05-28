import { create } from 'zustand';
import { api } from '../api/client';

interface UserSummary {
  id: string;
  email: string;
  displayName: string;
  roles: string[];
}

interface Profiles {
  arcade?: { playerId: string; level: number; isAdmin: boolean } | null;
  atelier?: { isVendor: boolean; vendorId?: string } | null;
  tlife?: { hasOnboarded: boolean } | null;
  priceproof?: { reputation: number; isModerator: boolean } | null;
  canvasvoices?: { hasGroups: boolean } | null;
  versusconnect?: {
    playerId: string;
    displayName: string;
    avatarUrl?: string | null;
    avgReliability: number;
    avgFun: number;
    ratingCount: number;
  } | null;
}

type Status = 'idle' | 'loading' | 'authenticated' | 'unauthenticated';

type SectionName = 'arcade' | 'atelier' | 'tlife' | 'priceproof' | 'canvasvoices' | 'versusconnect';

interface AuthState {
  token: string | null;
  expiresAt: string | null;
  user: UserSummary | null;
  profiles: Profiles;
  status: Status;
  setSession(token: string, expiresAt: string, user: UserSummary, profiles: Profiles): void;
  clear(): void;
  hasSection(s: SectionName): boolean;
  enableSection(s: SectionName): Promise<void>;
}

const STORAGE_KEY = 'ordinarygeeks.auth';

function loadInitial(): Pick<AuthState, 'token' | 'expiresAt' | 'user' | 'profiles' | 'status'> {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (raw) {
      const parsed = JSON.parse(raw) as { token: string; expiresAt: string; user: UserSummary; profiles: Profiles };
      return { ...parsed, status: 'authenticated' };
    }
  } catch {
    // fall through
  }
  return { token: null, expiresAt: null, user: null, profiles: {}, status: 'unauthenticated' };
}

export const useAuthStore = create<AuthState>((set, get) => ({
  ...loadInitial(),
  setSession(token, expiresAt, user, profiles) {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ token, expiresAt, user, profiles }));
    set({ token, expiresAt, user, profiles, status: 'authenticated' });
  },
  clear() {
    localStorage.removeItem(STORAGE_KEY);
    set({ token: null, expiresAt: null, user: null, profiles: {}, status: 'unauthenticated' });
  },
  hasSection(s) {
    return get().profiles?.[s] != null;
  },
  async enableSection(s) {
    const { data } = await api.post(`/api/me/sections/${s}`);
    const state = get();
    const nextProfiles: Profiles = { ...state.profiles, [s]: data.profile };
    set({ profiles: nextProfiles });
    if (state.token && state.expiresAt && state.user) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify({
        token: state.token,
        expiresAt: state.expiresAt,
        user: state.user,
        profiles: nextProfiles,
      }));
    }
  },
}));
