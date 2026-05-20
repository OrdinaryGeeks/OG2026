import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Link, useParams, useNavigate } from 'react-router-dom';
import { dataFilesApi } from '@arcade/api/endpoints';
import type { KindName } from '@arcade/types/api';
import { ApiError } from '@arcade/api/client';

export function DataFileListPage() {
  const { gameSlug = '', kind = '' } = useParams<{ gameSlug: string; kind: KindName }>();
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [search, setSearch] = useState('');

  const list = useQuery({
    queryKey: ['datafiles', gameSlug, kind, { search }],
    queryFn: () => dataFilesApi.list(gameSlug, { kind: kind as KindName, q: search || undefined, pageSize: 200 }),
    enabled: !!gameSlug && !!kind,
  });

  const remove = useMutation({
    mutationFn: ({ envelopeId }: { envelopeId: string }) =>
      dataFilesApi.remove(gameSlug, kind as KindName, envelopeId),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['datafiles', gameSlug, kind] }),
  });

  const duplicate = useMutation({
    mutationFn: ({ envelopeId }: { envelopeId: string }) =>
      dataFilesApi.duplicate(gameSlug, kind as KindName, envelopeId),
    onSuccess: (created) => {
      qc.invalidateQueries({ queryKey: ['datafiles', gameSlug, kind] });
      navigate(`/games/${gameSlug}/datafiles/${kind}/${encodeURIComponent(created.id)}`);
    },
  });

  if (!gameSlug || !kind) return null;

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <h2 style={{ margin: 0 }}>{kind}</h2>
        <span className="muted">in {gameSlug}</span>
        <div className="spacer" />
        <input
          placeholder="Search by name…"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          style={{ minWidth: 220 }}
        />
        <Link to={`/games/${gameSlug}/datafiles/${kind}/new`}>
          <button className="primary">New {kind}</button>
        </Link>
      </div>

      {list.isLoading && <div className="muted">Loading…</div>}
      {list.error && <div className="error-text">{(list.error as Error).message}</div>}

      {list.data && (
        <div className="card" style={{ padding: 0 }}>
          {list.data.items.length === 0 ? (
            <div style={{ padding: 16 }} className="muted">
              No {kind} envelopes yet. <Link to={`/games/${gameSlug}/datafiles/${kind}/new`}>Create one</Link>.
            </div>
          ) : (
            <table>
              <thead>
                <tr>
                  <th>Id</th>
                  <th>Name</th>
                  <th>Tags</th>
                  <th>Version</th>
                  <th>Updated</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {list.data.items.map((row) => (
                  <tr key={row.id}>
                    <td>
                      <Link to={`/games/${gameSlug}/datafiles/${kind}/${encodeURIComponent(row.envelopeId)}`}>
                        <code>{row.envelopeId}</code>
                      </Link>
                    </td>
                    <td>{row.name ?? <span className="muted">—</span>}</td>
                    <td className="muted">{row.tags?.join(', ') ?? ''}</td>
                    <td className="muted">{row.version}</td>
                    <td className="muted">{new Date(row.updatedAt).toLocaleString()}</td>
                    <td className="row" style={{ justifyContent: 'flex-end' }}>
                      <button
                        onClick={() => duplicate.mutate({ envelopeId: row.envelopeId })}
                        disabled={duplicate.isPending}
                      >
                        Duplicate
                      </button>
                      <button
                        className="danger"
                        disabled={remove.isPending}
                        onClick={() => {
                          if (confirm(`Delete ${row.envelopeId}?`)) {
                            remove.mutate({ envelopeId: row.envelopeId });
                          }
                        }}
                      >
                        Delete
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      )}

      {remove.error instanceof ApiError && (
        <div className="errors-panel">Delete failed: {remove.error.message}</div>
      )}
      {duplicate.error instanceof ApiError && (
        <div className="errors-panel">Duplicate failed: {duplicate.error.message}</div>
      )}
    </div>
  );
}
