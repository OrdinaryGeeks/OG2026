import { useCallback, useEffect, useRef, useState } from 'react';
import {
  HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel,
} from '@microsoft/signalr';
import { useAuthStore } from '@/auth/authStore';
import type { GinState } from '../types/ginRummyTypes';

export interface GinHubApi {
  state: GinState | null;
  error: string | null;
  connected: boolean;
  takeUpcard: () => Promise<void>;
  passUpcard: () => Promise<void>;
  drawStock: () => Promise<void>;
  drawDiscard: () => Promise<void>;
  discard: (code: string, knock: boolean) => Promise<void>;
  startWithBots: () => Promise<void>;
  leave: () => Promise<void>;
}

/** Owns the SignalR connection for one Gin Rummy table; state arrives
 *  per-connection (your hand is private). Joins on connect, re-joins on reconnect. */
export function useGinRummyHub(tableId: string, displayName: string): GinHubApi {
  const token = useAuthStore((s) => s.token);
  const [state, setState] = useState<GinState | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [connected, setConnected] = useState(false);
  const connRef = useRef<HubConnection | null>(null);

  useEffect(() => {
    if (!token || !tableId) return;

    const conn = new HubConnectionBuilder()
      .withUrl('/hubs/shuffleup/ginrummy', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    connRef.current = conn;

    conn.on('GinState', (s: GinState) => setState(s));
    conn.on('Error', (message: string) => setError(message));
    conn.onreconnected(() => { void conn.invoke('JoinTable', tableId, displayName); });

    conn.start()
      .then(() => {
        setConnected(true);
        return conn.invoke('JoinTable', tableId, displayName);
      })
      .catch(() => setError('Could not connect to the table.'));

    return () => {
      conn.off('GinState');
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
    takeUpcard: () => invoke('TakeUpcard'),
    passUpcard: () => invoke('PassUpcard'),
    drawStock: () => invoke('DrawStock'),
    drawDiscard: () => invoke('DrawDiscard'),
    discard: (code: string, knock: boolean) => invoke('Discard', code, knock),
    startWithBots: () => invoke('StartWithBots'),
    leave: async () => {
      const conn = connRef.current;
      if (conn?.state === HubConnectionState.Connected) {
        try { await conn.invoke('LeaveTable', tableId); } catch { /* ignore */ }
      }
    },
  };
}
