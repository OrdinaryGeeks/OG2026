import {
  createContext, useCallback, useContext, useEffect, useMemo,
  ReactNode,
} from 'react';
import { useAuthStore } from '../../../auth/authStore';
import type { AuthInfo } from '../types';

interface AuthState {
  auth: AuthInfo | null;
  baseUrl: string;
  loading: boolean;
  isAdmin: boolean;
  signIn: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string, displayName?: string)
    => Promise<void>;
  signOut: () => void;
  setBaseUrl: (url: string) => void;
}

const AuthContext = createContext<AuthState | null>(null);

/** Wraps the app so any component can call `useAuth()`. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const token = useAuthStore((s) => s.token);
  const expiresAt = useAuthStore((s) => s.expiresAt);
  const user = useAuthStore((s) => s.user);
  const status = useAuthStore((s) => s.status);
  const clear = useAuthStore((s) => s.clear);

  const auth = useMemo<AuthInfo | null>(() => {
    if (!token || !user || !expiresAt) return null;
    return {
      token,
      expiresAt,
      userId: user.id,
      email: user.email,
      displayName: user.displayName,
      isAdmin: user.roles.includes('Admin'),
    };
  }, [token, expiresAt, user]);

  const loading = status === 'idle' || status === 'loading';

  // Forced logouts triggered by 401s anywhere in the TLife API client.
  useEffect(() => {
    const onUnauth = () => clear();
    window.addEventListener('tlife:unauthorized', onUnauth);
    return () => window.removeEventListener('tlife:unauthorized', onUnauth);
  }, [clear]);

  const signOut = useCallback(() => { clear(); }, [clear]);

  const signIn = useCallback(async () => {
    throw new Error('TLife shares the main session — sign in via /login.');
  }, []);
  const register = useCallback(async () => {
    throw new Error('TLife shares the main session — register via /register.');
  }, []);
  const setBaseUrl = useCallback(() => { /* no-op: requests are relative */ }, []);

  const value = useMemo<AuthState>(
    () => ({
      auth,
      baseUrl: '',
      loading,
      isAdmin: auth?.isAdmin ?? false,
      signIn,
      register,
      signOut,
      setBaseUrl,
    }),
    [auth, loading, signIn, register, signOut, setBaseUrl],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
