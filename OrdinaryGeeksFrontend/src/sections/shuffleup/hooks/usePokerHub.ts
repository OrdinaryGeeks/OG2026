import { useCallback, useEffect, useRef, useState } from 'react';
import {
  HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel,
} from '@microsoft/signalr';
import { useAuthStore } from '@/auth/authStore';
import type { PokerState } from '../types/pokerTypes';

export interface PokerHubApi {
  state: PokerState | null;
  error: string | null;
  connected: boolean;
  chips: number | null;
  act: (action: string, amount?: number) => Promise<void>;
  discard: (codes: string[]) => Promise<void>;
  startWithBots: () => Promise<void>;
  leave: () => Promise<void>;
}

/** Owns the SignalR connection for one poker table. State arrives per-connection
 *  (your hole cards are private); joins on connect and re-joins on reconnect. */
export function usePokerHub(tableId: string, displayName: string): PokerHubApi {
  const token = useAuthStore((s) => s.token);
  const [state, setState] = useState<PokerState | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [connected, setConnected] = useState(false);
  const [chips, setChips] = useState<number | null>(null);
  const connRef = useRef<HubConnection | null>(null);

  useEffect(() => {
    if (!token || !tableId) return;

    const conn = new HubConnectionBuilder()
      .withUrl('/hubs/shuffleup/poker', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    connRef.current = conn;

    conn.on('PokerState', (s: PokerState) => setState(s));
    conn.on('ChipsUpdated', (c: number) => setChips(c));
    conn.on('Error', (message: string) => setError(message));
    conn.onreconnected(() => { void conn.invoke('JoinTable', tableId, displayName); });

    conn.start()
      .then(() => {
        setConnected(true);
        return conn.invoke('JoinTable', tableId, displayName);
      })
      .catch(() => setError('Could not connect to the table.'));

    return () => {
      conn.off('PokerState');
      conn.off('ChipsUpdated');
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
    chips,
    act: (action: string, amount = 0) => invoke('Act', action, amount),
    discard: (codes: string[]) => invoke('Discard', codes),
    startWithBots: () => invoke('StartWithBots'),
    leave: async () => {
      const conn = connRef.current;
      if (conn?.state === HubConnectionState.Connected) {
        try { await conn.invoke('LeaveTable', tableId); } catch { /* ignore */ }
      }
    },
  };
}
