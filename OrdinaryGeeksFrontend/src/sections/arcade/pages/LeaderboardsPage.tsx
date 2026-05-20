import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { gamesApi, leaderboardsApi } from '@arcade/api/endpoints';
import { useAuthStore } from '@arcade/auth/store';
import { useGameId } from '@arcade/hooks/useGameId';

/**
 * Read-only leaderboard viewer. Picks a game from the existing list,
 * lets the user type a leaderboard key (e.g. "speedrun-any", "score"),
 * and renders the top N rows.
 *
 * <p>The /leaderboards/{gameId}/{key} endpoint is AllowAnonymous, so
 * this works without a session — but the rest of the Arcade shell
 * still requires auth, so in practice the table is always rendered to
 * a logged-in user.</p>
 */
export function LeaderboardsPage() {
  const myPlayerId = useAuthStore((s) => s.user?.playerId);

  const games = useQuery({
    queryKey: ['games'],
    queryFn: () => gamesApi.list(),
    staleTime: 60_000,
  });

  const [gameId, setGameId] = useState<string>('');
  const [key, setKey] = useState<string>('score');
  const [limit, setLimit] = useState<number>(50);

  // Default to the first game once the list arrives.
  useEffect(() => {
    if (!gameId && games.data && games.data.length > 0) {
      setGameId(games.data[0].slug);
    }
  }, [games.data, gameId]);

  // Resolve slug → real Guid before hitting the leaderboard endpoint.
  // The /leaderboards route is keyed by GameId (Guid) on the server,
  // and /games returns slugs.
  const { realGameId, error: gameError } = useGameId(gameId);

  const leaderboard = useQuery({
    queryKey: ['leaderboard', realGameId, key, limit],
    queryFn: () => leaderboardsApi.top(realGameId!, key, { limit }),
    enabled: !!realGameId && !!key.trim(),
  });

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <h2 style={{ margin: 0 }}>Leaderboards</h2>
        <div className="spacer" />
      </div>

      <div className="card col" style={{ gap: 8 }}>
        <div className="row" style={{ gap: 8, alignItems: 'center' }}>
          <label htmlFor="lb-game" style={{ minWidth: 80 }}>Game</label>
          <select
            id="lb-game"
            value={gameId}
            onChange={(e) => setGameId(e.target.value)}
            disabled={games.isLoading || !games.data?.length}
            style={{ flexGrow: 1 }}
          >
            {!games.data?.length && <option value="">(no games)</option>}
            {games.data?.map((g) => (
              <option key={g.slug} value={g.slug}>
                {g.displayName}
              </option>
            ))}
          </select>
        </div>
        <div className="row" style={{ gap: 8, alignItems: 'center' }}>
          <label htmlFor="lb-key" style={{ minWidth: 80 }}>Key</label>
          <input
            id="lb-key"
            type="text"
            value={key}
            onChange={(e) => setKey(e.target.value)}
            placeholder='e.g. "score", "speedrun-any"'
            maxLength={64}
            style={{ flexGrow: 1 }}
          />
        </div>
        <div className="row" style={{ gap: 8, alignItems: 'center' }}>
          <label htmlFor="lb-limit" style={{ minWidth: 80 }}>Top</label>
          <input
            id="lb-limit"
            type="number"
            min={1}
            max={500}
            value={limit}
            onChange={(e) => setLimit(Math.max(1, Math.min(500, Number(e.target.value) || 50)))}
            style={{ width: 100 }}
          />
        </div>
      </div>

      {gameError && (
        <div className="error-text">
          Couldn't resolve game: {gameError.message}
        </div>
      )}

      {leaderboard.isLoading && <div className="muted">Loading scores…</div>}
      {leaderboard.error && (
        <div className="error-text">
          Failed to load leaderboard: {(leaderboard.error as Error).message}
        </div>
      )}

      {leaderboard.data && leaderboard.data.length === 0 && (
        <div className="card muted">
          No scores for <code>{key}</code> on this game yet.
        </div>
      )}

      {leaderboard.data && leaderboard.data.length > 0 && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th style={{ width: 50 }}>#</th>
                <th>Player</th>
                <th>Score</th>
                <th>Elo</th>
                <th>Submitted</th>
              </tr>
            </thead>
            <tbody>
              {leaderboard.data.map((r) => {
                const mine = r.playerId === myPlayerId;
                return (
                  <tr key={r.playerId} style={mine ? { fontWeight: 600 } : undefined}>
                    <td className="muted">{r.rank}</td>
                    <td>
                      {r.displayName}
                      {mine && <span className="muted"> · you</span>}
                    </td>
                    <td>{r.score.toLocaleString()}</td>
                    <td className="muted">{r.eloRating ?? '—'}</td>
                    <td className="muted">{new Date(r.submittedAt).toLocaleString()}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
