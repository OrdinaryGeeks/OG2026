import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { gamesApi } from '@arcade/api/endpoints';

export function GamesListPage() {
  const { data, isLoading, error } = useQuery({
    queryKey: ['games'],
    queryFn: () => gamesApi.list(),
  });

  if (isLoading) return <div className="muted">Loading games…</div>;
  if (error) return <div className="error-text">Failed to load games: {(error as Error).message}</div>;

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <h2 style={{ margin: 0 }}>Games</h2>
        <div className="spacer" />
        <button className="primary" disabled title="Create game UI is not yet implemented; create games via API for now.">
          New game
        </button>
      </div>

      {data && data.length === 0 && (
        <div className="card muted">No games yet. Create one via <code>POST /api/arcade/v1/games</code>.</div>
      )}

      {data && data.length > 0 && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>Slug</th>
                <th>Name</th>
                <th>Modes</th>
                <th>Players</th>
              </tr>
            </thead>
            <tbody>
              {data.map((g) => (
                <tr key={g.slug}>
                  <td><Link to={`/games/${g.slug}`}>{g.slug}</Link></td>
                  <td>{g.displayName}</td>
                  <td className="muted">{g.supportedModes.join(', ')}</td>
                  <td className="muted">
                    {g.minPlayers ?? 1}–{g.maxPlayers ?? 1}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
