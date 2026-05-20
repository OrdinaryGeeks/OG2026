import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { gamesApi, roomsApi } from '@arcade/api/endpoints';
import type { RoomConnection } from '@arcade/types/api';

/**
 * Multiplayer rooms list + create. The "join" action returns a
 * RoomConnection — we surface the WS URL + hub token so the player can
 * paste them into a game client (no in-browser WS client lives here yet).
 *
 * <p>Filtering: the backend keys on game slug, so the dropdown is built
 * from the existing games list. State filter is fixed to "open" for now.</p>
 */
export function RoomsPage() {
  const qc = useQueryClient();
  const [gameFilter, setGameFilter] = useState('');
  const [creating, setCreating] = useState(false);
  const [connection, setConnection] = useState<RoomConnection | null>(null);

  const games = useQuery({
    queryKey: ['games'],
    queryFn: () => gamesApi.list(),
    staleTime: 60_000,
  });

  const rooms = useQuery({
    queryKey: ['arcade', 'rooms', gameFilter],
    queryFn: () => roomsApi.list({ gameId: gameFilter || undefined, state: 'open' }),
    placeholderData: (previous) => previous,
  });

  const joinMutation = useMutation({
    mutationFn: (id: string) => roomsApi.join(id),
    onSuccess: (conn) => {
      setConnection(conn);
      void qc.invalidateQueries({ queryKey: ['arcade', 'rooms'] });
    },
  });

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row" style={{ alignItems: 'center' }}>
        <h2 style={{ margin: 0 }}>Rooms</h2>
        <div className="spacer" />
        <button className="primary" onClick={() => setCreating(true)}>
          New room
        </button>
      </div>

      <div className="row" style={{ gap: 8, alignItems: 'center' }}>
        <label htmlFor="rooms-game">Filter by game</label>
        <select
          id="rooms-game"
          value={gameFilter}
          onChange={(e) => setGameFilter(e.target.value)}
          style={{ flexGrow: 1, maxWidth: 320 }}
        >
          <option value="">All games</option>
          {games.data?.map((g) => (
            <option key={g.slug} value={g.slug}>
              {g.displayName}
            </option>
          ))}
        </select>
      </div>

      {connection && (
        <div className="card col" style={{ gap: 4, borderLeft: '4px solid #4caf50' }}>
          <strong>Connection ready</strong>
          <div className="muted" style={{ fontSize: 12 }}>
            Paste these into the game client. The hub token expires at{' '}
            {new Date(connection.tokenExpiresAt).toLocaleString()}.
          </div>
          <code style={{ wordBreak: 'break-all' }}>{connection.wsUrl}</code>
          <div className="row" style={{ gap: 8 }}>
            <div className="spacer" />
            <button onClick={() => setConnection(null)}>Dismiss</button>
          </div>
        </div>
      )}

      {rooms.isLoading && <div className="muted">Loading rooms…</div>}
      {rooms.error && (
        <div className="error-text">{(rooms.error as Error).message}</div>
      )}

      {rooms.data && rooms.data.length === 0 && (
        <div className="card muted">
          {gameFilter ? `No open rooms for ${gameFilter}.` : 'No open rooms right now.'}
        </div>
      )}

      {rooms.data && rooms.data.length > 0 && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>Game</th>
                <th>Mode</th>
                <th>Players</th>
                <th>Ranked</th>
                <th>Created</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {rooms.data.map((r) => (
                <tr key={r.id}>
                  <td>{r.gameId}</td>
                  <td className="muted">{r.mode}</td>
                  <td className="muted">{r.playersCount}/{r.maxPlayers}</td>
                  <td className="muted">{r.isRanked ? 'yes' : 'no'}</td>
                  <td className="muted">{new Date(r.createdAt).toLocaleString()}</td>
                  <td>
                    <div className="row" style={{ gap: 4, justifyContent: 'flex-end' }}>
                      <button
                        onClick={() => joinMutation.mutate(r.id)}
                        disabled={joinMutation.isPending}
                      >
                        Join
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {creating && (
        <CreateRoomDialog
          gameSlugs={games.data?.map((g) => g.slug) ?? []}
          onClose={() => setCreating(false)}
          onCreated={(conn) => {
            setConnection(conn);
            setCreating(false);
            void qc.invalidateQueries({ queryKey: ['arcade', 'rooms'] });
          }}
        />
      )}
    </div>
  );
}

function CreateRoomDialog({ gameSlugs, onClose, onCreated }: {
  gameSlugs: string[];
  onClose: () => void;
  onCreated: (conn: RoomConnection) => void;
}) {
  const [gameId, setGameId] = useState(gameSlugs[0] ?? '');
  const [mode, setMode] = useState('multiplayer-coop');
  const [maxPlayers, setMaxPlayers] = useState(4);
  const [isRanked, setIsRanked] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const mutation = useMutation({
    mutationFn: () => roomsApi.create({ gameId, mode, maxPlayers, isRanked }),
    onSuccess: onCreated,
    onError: (e: Error) => setError(e.message),
  });

  return (
    <div className="modal-backdrop" onClick={onClose} style={{
      position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.5)',
      display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 100,
    }}>
      <form
        className="card col"
        onClick={(e) => e.stopPropagation()}
        onSubmit={(e) => { e.preventDefault(); mutation.mutate(); }}
        style={{ gap: 12, minWidth: 360 }}
      >
        <h3 style={{ margin: 0 }}>Create room</h3>

        {error && <div className="error-text">{error}</div>}

        <label className="col" style={{ gap: 4 }}>
          <span>Game</span>
          <select value={gameId} onChange={(e) => setGameId(e.target.value)} required>
            {gameSlugs.length === 0 && <option value="">(no games)</option>}
            {gameSlugs.map((s) => <option key={s} value={s}>{s}</option>)}
          </select>
        </label>
        <label className="col" style={{ gap: 4 }}>
          <span>Mode</span>
          <input
            type="text"
            value={mode}
            onChange={(e) => setMode(e.target.value)}
            placeholder="e.g. multiplayer-coop, multiplayer-vs"
            required
          />
        </label>
        <label className="col" style={{ gap: 4 }}>
          <span>Max players</span>
          <input
            type="number"
            min={1}
            max={32}
            value={maxPlayers}
            onChange={(e) => setMaxPlayers(Math.max(1, Math.min(32, Number(e.target.value) || 4)))}
          />
        </label>
        <label className="row" style={{ gap: 8, alignItems: 'center' }}>
          <input
            type="checkbox"
            checked={isRanked}
            onChange={(e) => setIsRanked(e.target.checked)}
          />
          <span>Ranked</span>
        </label>

        <div className="row" style={{ gap: 8, justifyContent: 'flex-end' }}>
          <button type="button" onClick={onClose} disabled={mutation.isPending}>Cancel</button>
          <button type="submit" className="primary" disabled={mutation.isPending || !gameId}>
            {mutation.isPending ? 'Creating…' : 'Create'}
          </button>
        </div>
      </form>
    </div>
  );
}
