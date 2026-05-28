import { useCallback, useEffect, useRef, useState } from 'react';
import {
  HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel,
} from '@microsoft/signalr';
import { useAuthStore } from '@/auth/authStore';
import type { TableState } from '../types/types';

export interface BlackjackHubApi {
  state: TableState | null;
  error: string | null;
  connected: boolean;
  placeBet: (amount: number) => Promise<void>;
  hit: () => Promise<void>;
  stand: () => Promise<void>;
  double: () => Promise<void>;
  split: () => Promise<void>;
  leave: () => Promise<void>;
}

/**
 * Owns the SignalR connection for one blackjack table. Joins on connect,
 * re-joins on reconnect, and tears the socket down on unmount (the seat is kept
 * server-side; an explicit `leave()` frees it). `onChips` fires on ChipsUpdated.
 */
export function useBlackjackHub(
  tableId: string,
  displayName: string,
  onChips?: (chips: number) => void,
): BlackjackHubApi {
  const token = useAuthStore((s) => s.token);
  const [state, setState] = useState<TableState | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [connected, setConnected] = useState(false);
  const connRef = useRef<HubConnection | null>(null);
  const onChipsRef = useRef(onChips);
  onChipsRef.current = onChips;

  useEffect(() => {
    if (!token || !tableId) return;

    const conn = new HubConnectionBuilder()
      .withUrl('/hubs/shuffleup/blackjack', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    connRef.current = conn;

    conn.on('TableState', (s: TableState) => setState(s));
    conn.on('ChipsUpdated', (chips: number) => onChipsRef.current?.(chips));
    conn.on('Error', (message: string) => setError(message));
    conn.onreconnected(() => { void conn.invoke('JoinTable', tableId, displayName); });

    conn.start()
      .then(() => {
        setConnected(true);
        return conn.invoke('JoinTable', tableId, displayName);
      })
      .catch(() => setError('Could not connect to the table.'));

    return () => {
      conn.off('TableState');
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
    placeBet: (amount: number) => invoke('PlaceBet', amount),
    hit: () => invoke('Hit'),
    stand: () => invoke('Stand'),
    double: () => invoke('DoubleDown'),
    split: () => invoke('Split'),
    leave: async () => {
      const conn = connRef.current;
      if (conn?.state === HubConnectionState.Connected) {
        try { await conn.invoke('LeaveTable', tableId); } catch { /* ignore */ }
      }
    },
  };
}
