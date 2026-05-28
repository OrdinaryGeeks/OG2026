import { useQuery } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router-dom';
import { gamesApi } from '@arcade/api/endpoints';
import { useAuthStore as useArcadeStore } from '@arcade/auth/store';

export function GamesListPage() {
  const navigate = useNavigate();
  const isAdmin = useArcadeStore((s) => s.user?.isAdmin ?? false);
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
        {isAdmin && (
          <button className="primary" onClick={() => navigate('/arcade/games/new')}>
            New game
          </button>
        )}
      </div>

      {data && data.length === 0 && (
        <div className="card muted">
          No games yet.{' '}
          {isAdmin
            ? <>Click <strong>New game</strong> above to create one.</>
            : <>Ask an admin to create one.</>}
        </div>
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
