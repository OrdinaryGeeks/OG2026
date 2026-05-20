import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { gamesApi, schemasApi } from '@arcade/api/endpoints';

export function GameDetailPage() {
  const { gameSlug = '' } = useParams<{ gameSlug: string }>();

  const game = useQuery({
    queryKey: ['game', gameSlug],
    queryFn: () => gamesApi.get(gameSlug),
    enabled: !!gameSlug,
  });

  const kinds = useQuery({
    queryKey: ['kinds'],
    queryFn: () => schemasApi.kinds(),
    staleTime: Infinity,
  });

  if (!gameSlug) return null;
  if (game.isLoading) return <div className="muted">Loading…</div>;
  if (game.error) return <div className="error-text">{(game.error as Error).message}</div>;
  if (!game.data) return null;

  const data = game.data.data as { displayName?: string; description?: string; supportedModes?: string[] };

  return (
    <div className="col" style={{ gap: 16 }}>
      <div>
        <h2 style={{ margin: 0 }}>{data.displayName ?? gameSlug}</h2>
        <div className="muted">{game.data.kind} · v{game.data.version}</div>
      </div>

      <div className="card">
        <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>
          Description
        </div>
        <div>{data.description ?? <span className="muted">No description.</span>}</div>
      </div>

      <div className="card">
        <div className="row" style={{ marginBottom: 12 }}>
          <h3 style={{ margin: 0 }}>Data files</h3>
        </div>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(180px, 1fr))', gap: 8 }}>
          {kinds.data?.map((k) => (
            <Link
              key={k.kind}
              to={`/games/${gameSlug}/datafiles/${k.kind}`}
              className="card"
              style={{ textAlign: 'center', color: 'inherit' }}
            >
              {k.kind}
            </Link>
          ))}
        </div>
      </div>
    </div>
  );
}
