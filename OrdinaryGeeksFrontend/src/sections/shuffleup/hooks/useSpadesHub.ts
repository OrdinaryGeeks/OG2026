import { useCallback, useEffect, useRef, useState } from 'react';
import {
  HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel,
} from '@microsoft/signalr';
import { useAuthStore } from '@/auth/authStore';
import type { SpadesState } from '../types/spadesTypes';

export interface SpadesHubApi {
  state: SpadesState | null;
  error: string | null;
  connected: boolean;
  placeBid: (bid: number) => Promise<void>;
  playCard: (code: string) => Promise<void>;
  startWithBots: () => Promise<void>;
  leave: () => Promise<void>;
}

/** Owns the SignalR connection for one Spades table. State arrives per-connection
 *  (your hand is private); joins on connect and re-joins on reconnect. */
export function useSpadesHub(tableId: string, displayName: string): SpadesHubApi {
  const token = useAuthStore((s) => s.token);
  const [state, setState] = useState<SpadesState | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [connected, setConnected] = useState(false);
  const connRef = useRef<HubConnection | null>(null);

  useEffect(() => {
    if (!token || !tableId) return;

    const conn = new HubConnectionBuilder()
      .withUrl('/hubs/shuffleup/spades', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    connRef.current = conn;

    conn.on('SpadesState', (s: SpadesState) => setState(s));
    conn.on('Error', (message: string) => setError(message));
    conn.onreconnected(() => { void conn.invoke('JoinTable', tableId, displayName); });

    conn.start()
      .then(() => {
        setConnected(true);
        return conn.invoke('JoinTable', tableId, displayName);
      })
      .catch(() => setError('Could not connect to the table.'));

    return () => {
      conn.off('SpadesState');
      conn.off('Error');
      void conn.stop();
      connRef.current = null;
    };
  }, [tableId, token, displayName]);

  const invoke = useCallback(async (method: string, ...args: unknown[]) => {
    const conn = connRef.current;
    if (conn?.state !== HubConnectionState.Connected) return;
    setError(null);
    try {
      await conn.invoke(method, tableId, ...args);
    } catch {
      setError('Action failed — try again.');
    }
  }, [tableId]);

  return {
    state,
    error,
    connected,
    placeBid: (bid: number) => invoke('PlaceBid', bid),
    playCard: (code: string) => invoke('PlayCard', code),
    startWithBots: () => invoke('StartWithBots'),
    leave: async () => {
      const conn = connRef.current;
      if (conn?.state === HubConnectionState.Connected) {
        try { await conn.invoke('LeaveTable', tableId); } catch { /* ignore */ }
      }
    },
  };
}
