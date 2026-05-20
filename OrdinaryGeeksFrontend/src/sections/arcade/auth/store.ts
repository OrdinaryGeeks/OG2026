import { create } from 'zustand';
import { api } from '@/api/client';
import { useAuthStore as useUnifiedStore } from '@/auth/authStore';
import { setBearerTokenSupplier, setUnauthorizedHandler } from '@arcade/api/client';
import type { MeResponse } from '@arcade/types/api';

/**
 * Bridge: <strong>this hook is a mirror of the unified <code>authStore</code>,
 * not a separate session.</strong> Existing arcade pages call <code>useAuthStore</code>
 * with the legacy shape (`token`, `user: MeResponse`, `status`, `login`,
 * `logout`, etc.); we preserve that surface so callers don't have to change,
 * but every read pulls from <code>@/auth/authStore</code> and every write
 * goes through the same unified store. There is no longer an
 * <code>arcadeforge.admin.token</code> localStorage key — the unified store
 * owns persistence under <code>ordinarygeeks.auth</code>.
 *
 * <p>
 * Admin-required login is still enforced here: <code>login()</code> posts to
 * the unified auth endpoint, then checks <code>profiles.arcade.isAdmin</code>
 * on the resulting session. A non-admin login is reverted (unified session
 * cleared) and an error message is set on the local mirror so the existing
 * <code>LoginPage</code> banner still works.
 * </p>
 */
interface AuthState {
  token: string | null;
  expiresAt: string | null;
  user: MeResponse | null;
  status: 'idle' | 'loading' | 'authenticated' | 'unauthenticated';
  error: string | null;

  login: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
  refreshMe: () => Promise<void>;
  clear: () => void;
}

/**
 * Projects the unified store into the legacy <code>MeResponse</code> shape
 * the arcade pages expect. <code>avatarRef</code> isn't carried on the
 * unified profile yet — defaulted to null. Callers that need a real avatar
 * should add it to <code>Profiles.arcade</code> on the unified store.
 */
function projectMe(): MeResponse | null {
  const s = useUnifiedStore.getState();
  if (!s.user || !s.profiles.arcade) return null;
  return {
    playerId: s.profiles.arcade.playerId,
    displayName: s.user.displayName,
    isAdmin: s.profiles.arcade.isAdmin,
    avatarRef: null,
  };
}

function projectStatus(): AuthState['status'] {
  // Map the unified status verbatim; both stores use the same vocabulary.
  return useUnifiedStore.getState().status;
}

export const useAuthStore = create<AuthState>((set, get) => ({
  token: useUnifiedStore.getState().token,
  expiresAt: useUnifiedStore.getState().expiresAt,
  user: projectMe(),
  status: projectStatus(),
  error: null,

  login: async (email, password) => {
    set({ status: 'loading', error: null });
    try {
      const { data } = await api.post<{
        accessToken: string;
        expiresAt: string;
        user: { id: string; email: string; displayName: string; roles: string[] };
        profiles?: {
          arcade?: { playerId: string; level: number; isAdmin: boolean } | null;
        };
      }>('/api/auth/login', { email, password });

      const profiles = data.profiles ?? {};
      useUnifiedStore.getState().setSession(data.accessToken, data.expiresAt, data.user, profiles);

      if (!profiles.arcade?.isAdmin) {
        // Roll back the just-issued session: the arcade admin UI doesn't
        // accept non-admin accounts even if they hold a valid token. Match
        // the pre-bridge behavior so the existing LoginPage error banner
        // ("This account does not have admin access.") still appears.
        useUnifiedStore.getState().clear();
        set({ status: 'unauthenticated', error: 'This account does not have admin access.', user: null, token: null });
        return;
      }
      // Mirror happens via the subscription below; this set() is a safety
      // net for components that read immediately after `await login(...)`.
      set({
        token: data.accessToken,
        expiresAt: data.expiresAt,
        user: projectMe(),
        status: 'authenticated',
        error: null,
      });
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Login failed';
      useUnifiedStore.getState().clear();
      set({ status: 'unauthenticated', error: msg, token: null, user: null });
    }
  },

  logout: async () => {
    try {
      await api.post('/api/auth/logout');
    } catch {
      // Same as pre-bridge: server-side logout failure is non-fatal; the
      // local + unified state is cleared regardless so the user is logged
      // out from the SPA's perspective.
    }
    get().clear();
  },

  refreshMe: async () => {
    if (!useUnifiedStore.getState().token) {
      set({ status: 'unauthenticated' });
      return;
    }
    try {
      // Unified /me populates the unified store. No separate arcade /me
      // call — the unified profile already carries the arcade-specific
      // fields under profiles.arcade.
      const { data } = await api.get<{
        user: { id: string; email: string; displayName: string; roles: string[] };
        profiles?: Record<string, unknown>;
      }>('/api/me');
      const prev = useUnifiedStore.getState();
      if (prev.token && prev.expiresAt) {
        useUnifiedStore.getState().setSession(prev.token, prev.expiresAt, data.user, (data.profiles ?? {}) as any);
      }
      set({ user: projectMe(), status: 'authenticated' });
    } catch {
      get().clear();
    }
  },

  clear: () => {
    useUnifiedStore.getState().clear();
    set({ token: null, expiresAt: null, user: null, status: 'unauthenticated', error: null });
  },
}));

// Mirror unified store changes into this bridge. Without this, components
// that subscribe to `useAuthStore((s) => s.token)` wouldn't see the global
// login that happens via the main `/login` page (where the user signs in
// once and then navigates into the arcade section).
useUnifiedStore.subscribe((s) => {
  useAuthStore.setState({
    token: s.token,
    expiresAt: s.expiresAt,
    user: projectMe(),
    status: s.status,
  });
});

// Wire the arcade API client to read the token + react to 401s. Done once at
// module load. The token supplier reads from this bridge because the bridge's
// state is always in sync with the unified store; either source works but
// going through the bridge keeps the dependency direction one-way.
setBearerTokenSupplier(() => useAuthStore.getState().token);
setUnauthorizedHandler(() => useAuthStore.getState().clear());
