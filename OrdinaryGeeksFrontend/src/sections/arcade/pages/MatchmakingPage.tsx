import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { gamesApi, matchmakingApi, partiesApi } from '@arcade/api/endpoints';
import { useAuthStore } from '@arcade/auth/store';
import { useGameId } from '@arcade/hooks/useGameId';

/**
 * Matchmaking queue UI. Pick a game (slug → Guid via gamesApi.get), a
 * mode, and ranked/unranked, then submit to the queue. Status polls
 * every 2 s until the matcher pairs the player into a room (status =
 * "assigned" with a roomId) or the entry expires.
 *
 * <p>The MatchmakingWorker runs at a 3 s tick on the backend; 2 s
 * polling here means worst-case ~5 s from submit to "assigned" landing
 * in the UI. Cheap because the response payload is tiny.</p>
 */
export function MatchmakingPage() {
  const qc = useQueryClient();

  const games = useQuery({
    queryKey: ['games'],
    queryFn: () => gamesApi.list(),
    staleTime: 60_000,
  });

  const [gameSlug, setGameSlug] = useState('');
  const [mode, setMode] = useState('multiplayer-coop');
  const [ranked, setRanked] = useState(false);
  const [partyId, setPartyId] = useState<string>('');
  const [queueEntryId, setQueueEntryId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Resolve slug → Guid (matchmaking queue expects the entity GUID).
  const { realGameId } = useGameId(gameSlug);

  // Pull the caller's parties; we only allow queueing as a party when
  // the caller owns at least one. Server enforces the ownership check
  // too — this is just an early UI gate.
  const myPlayerId = useAuthStore((s) => s.user?.playerId);
  const parties = useQuery({
    queryKey: ['arcade', 'parties'],
    queryFn: () => partiesApi.list(),
    staleTime: 30_000,
  });
  const ownedParties = useMemo(
    () => parties.data?.filter((p) => p.ownerId === myPlayerId) ?? [],
    [parties.data, myPlayerId],
  );

  // Profile the player's current rank for the chosen game. Only meaningful
  // for ranked queueing, but harmless to fetch either way — the response
  // also tells us the starting Elo so the unranked path can hint at how
  // a future ranked submission will be bracketed.
  const profile = useQuery({
    queryKey: ['arcade', 'matchmaking', 'profile', realGameId],
    queryFn: () => matchmakingApi.profile(realGameId!),
    enabled: !!realGameId,
    staleTime: 30_000,
  });

  const queueMutation = useMutation({
    mutationFn: () => {
      if (!realGameId) throw new Error('Pick a game first.');
      return matchmakingApi.queue({
        gameId: realGameId,
        mode,
        ranked,
        partyId: partyId || null,
      });
    },
    onSuccess: (r) => {
      setQueueEntryId(r.queueEntryId);
      setError(null);
    },
    onError: (e: Error) => setError(e.message),
  });

  // Poll status while we have an active queue entry.
  const status = useQuery({
    queryKey: ['arcade', 'matchmaking', queueEntryId],
    queryFn: () => matchmakingApi.status(queueEntryId!),
    enabled: !!queueEntryId,
    refetchInterval: (q) => {
      const data = q.state.data;
      // Stop polling once we've reached a terminal state.
      if (!data || data.status === 'queued') return 2000;
      return false;
    },
    // Don't keep stale "assigned" data after we clear the entry.
    gcTime: 0,
  });

  const cancelMutation = useMutation({
    mutationFn: () => matchmakingApi.cancel(queueEntryId!),
    onSuccess: () => {
      setQueueEntryId(null);
      void qc.invalidateQueries({ queryKey: ['arcade', 'matchmaking'] });
    },
  });

  // When status flips to "assigned" or "expired", stop the active-entry
  // state so the user can submit a new request without manually clearing.
  useEffect(() => {
    if (status.data && status.data.status !== 'queued') {
      // Keep the row visible for ~5 seconds then auto-clear so we don't
      // strand the UI in a terminal state.
      const t = setTimeout(() => setQueueEntryId(null), 5000);
      return () => clearTimeout(t);
    }
  }, [status.data]);

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row" style={{ alignItems: 'center' }}>
        <h2 style={{ margin: 0 }}>Matchmaking</h2>
        <div className="spacer" />
      </div>

      <div className="card col" style={{ gap: 8 }}>
        <label className="col" style={{ gap: 4 }}>
          <span>Game</span>
          <select
            value={gameSlug}
            onChange={(e) => setGameSlug(e.target.value)}
            disabled={!!queueEntryId}
          >
            <option value="">(pick a game)</option>
            {games.data?.map((g) => (
              <option key={g.slug} value={g.slug}>{g.displayName}</option>
            ))}
          </select>
        </label>
        <label className="col" style={{ gap: 4 }}>
          <span>Mode</span>
          <input
            type="text"
            value={mode}
            onChange={(e) => setMode(e.target.value)}
            placeholder="e.g. multiplayer-coop, multiplayer-vs"
            disabled={!!queueEntryId}
          />
        </label>
        <label className="row" style={{ gap: 8, alignItems: 'center' }}>
          <input
            type="checkbox"
            checked={ranked}
            onChange={(e) => setRanked(e.target.checked)}
            disabled={!!queueEntryId}
          />
          <span>Ranked</span>
        </label>
        {ownedParties.length > 0 && (
          <label className="col" style={{ gap: 4 }}>
            <span>Queue as party</span>
            <select
              value={partyId}
              onChange={(e) => setPartyId(e.target.value)}
              disabled={!!queueEntryId}
            >
              <option value="">Solo (just me)</option>
              {ownedParties.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.name ?? `Party ${p.id.slice(0, 8)}`}
                </option>
              ))}
            </select>
            <span className="muted" style={{ fontSize: 12 }}>
              All members queue together; matched into the same room or none.
            </span>
          </label>
        )}
      </div>

      {profile.data && (
        <div className="card col" style={{ gap: 4 }}>
          <div className="row" style={{ alignItems: 'baseline', gap: 8 }}>
            <strong>Your skill bracket</strong>
            <div className="spacer" />
            <span className="muted" style={{ fontSize: 12 }}>
              {profile.data.placed
                ? <>last updated {new Date(profile.data.lastUpdated!).toLocaleDateString()}</>
                : 'unplaced'}
            </span>
          </div>
          <div className="row" style={{ gap: 16, alignItems: 'baseline' }}>
            <div>
              <div style={{ fontSize: 24, fontWeight: 600 }}>{profile.data.elo}</div>
              <div className="muted" style={{ fontSize: 12 }}>Elo</div>
            </div>
            <div>
              <div style={{ fontSize: 24, fontWeight: 600 }}>{profile.data.bucket}</div>
              <div className="muted" style={{ fontSize: 12 }}>
                bucket ({profile.data.bucketSize} pts wide)
              </div>
            </div>
            <div className="spacer" />
          </div>
          {!profile.data.placed && (
            <div className="muted" style={{ fontSize: 12 }}>
              You haven't earned a ranked score yet — placement happens on your first
              successful match submit. Starting at {profile.data.startingElo}.
            </div>
          )}
          {ranked && (
            <div className="muted" style={{ fontSize: 12 }}>
              Ranked queue starts exact-bucket only and widens by one bucket every
              30 seconds you're in queue, up to a 10-bucket spread.
            </div>
          )}
        </div>
      )}

      {error && <div className="error-text">{error}</div>}

      {!queueEntryId && (
        <button
          className="primary"
          onClick={() => queueMutation.mutate()}
          disabled={!gameSlug || !mode || queueMutation.isPending || !realGameId}
        >
          {queueMutation.isPending ? 'Submitting…' : 'Queue up'}
        </button>
      )}

      {queueEntryId && status.data && (
        <QueueStatusCard
          status={status.data.status}
          roomId={status.data.roomId}
          onCancel={() => cancelMutation.mutate()}
          canceling={cancelMutation.isPending}
        />
      )}
    </div>
  );
}

function QueueStatusCard({ status, roomId, onCancel, canceling }: {
  status: 'queued' | 'assigned' | 'expired';
  roomId: string | null;
  onCancel: () => void;
  canceling: boolean;
}) {
  if (status === 'queued') {
    return (
      <div className="card col" style={{ gap: 4, borderLeft: '4px solid #2196f3' }}>
        <strong>In queue…</strong>
        <div className="muted">
          The matchmaker pairs players every ~3 seconds. You can cancel any time.
        </div>
        <div className="row" style={{ gap: 8 }}>
          <div className="spacer" />
          <button onClick={onCancel} disabled={canceling}>
            {canceling ? 'Cancelling…' : 'Cancel'}
          </button>
        </div>
      </div>
    );
  }

  if (status === 'assigned') {
    return (
      <div className="card col" style={{ gap: 4, borderLeft: '4px solid #4caf50' }}>
        <strong>Match found.</strong>
        <div className="muted">
          You've been placed in room <code>{roomId}</code>. Head to the
          Rooms page and click Join to retrieve a connection.
        </div>
      </div>
    );
  }

  return (
    <div className="card col" style={{ gap: 4, borderLeft: '4px solid #ff9800' }}>
      <strong>Queue entry expired.</strong>
      <div className="muted">
        No match within the time limit. Submit again to try once more.
      </div>
    </div>
  );
}
