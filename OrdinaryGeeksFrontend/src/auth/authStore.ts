import { create } from 'zustand';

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
}

type Status = 'idle' | 'loading' | 'authenticated' | 'unauthenticated';

interface AuthState {
  token: string | null;
  expiresAt: string | null;
  user: UserSummary | null;
  profiles: Profiles;
  status: Status;
  setSession(token: string, expiresAt: string, user: UserSummary, profiles: Profiles): void;
  clear(): void;
  hasSection(s: 'arcade' | 'atelier' | 'tlife' | 'priceproof' | 'canvasvoices'): boolean;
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
}));
