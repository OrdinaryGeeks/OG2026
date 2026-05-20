import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { dataFilesApi, gamesApi, questsApi } from '@arcade/api/endpoints';
import { useGameId } from '@arcade/hooks/useGameId';

/**
 * Per-game quest progress. Mirrors the CampaignsPage shape: pick a game,
 * see the caller's in-progress quests with abandon buttons, plus a list of
 * QuestDefinition envelopes the player hasn't started yet.
 *
 * <p>The quest endpoint's step shape is free-form (it's whatever the
 * QuestDefinition envelope defined). We render the parsed JSON in a
 * &lt;details&gt; so the player can drill in without it overwhelming the
 * row.</p>
 */
export function QuestsPage() {
  const qc = useQueryClient();
  const games = useQuery({
    queryKey: ['games'],
    queryFn: () => gamesApi.list(),
    staleTime: 60_000,
  });

  const [gameSlug, setGameSlug] = useState('');
  useEffect(() => {
    if (!gameSlug && games.data && games.data.length > 0) {
      setGameSlug(games.data[0].slug);
    }
  }, [games.data, gameSlug]);

  const { realGameId } = useGameId(gameSlug);

  const progress = useQuery({
    queryKey: ['arcade', 'quests', realGameId],
    queryFn: () => questsApi.list(realGameId!),
    enabled: !!realGameId,
  });

  const definitions = useQuery({
    queryKey: ['arcade', 'datafiles', gameSlug, 'QuestDefinition'],
    queryFn: () => dataFilesApi.list(gameSlug, { kind: 'QuestDefinition' }),
    enabled: !!gameSlug,
  });

  const startedIds = useMemo(
    () => new Set(progress.data?.map((p) => p.questId) ?? []),
    [progress.data],
  );

  function invalidate() {
    void qc.invalidateQueries({ queryKey: ['arcade', 'quests', realGameId] });
  }

  const startMutation = useMutation({
    mutationFn: (questId: string) => questsApi.start(realGameId!, questId),
    onSuccess: invalidate,
  });
  const abandonMutation = useMutation({
    mutationFn: (questId: string) => questsApi.abandon(questId, realGameId!),
    onSuccess: invalidate,
  });

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row" style={{ alignItems: 'center' }}>
        <h2 style={{ margin: 0 }}>Quests</h2>
        <div className="spacer" />
      </div>

      <div className="card col" style={{ gap: 8 }}>
        <label className="col" style={{ gap: 4 }}>
          <span>Game</span>
          <select value={gameSlug} onChange={(e) => setGameSlug(e.target.value)}>
            {!games.data?.length && <option value="">(no games)</option>}
            {games.data?.map((g) => (
              <option key={g.slug} value={g.slug}>{g.displayName}</option>
            ))}
          </select>
        </label>
      </div>

      <h3 style={{ margin: 0 }}>In progress</h3>
      {progress.isLoading && <div className="muted">Loading progress…</div>}
      {progress.error && (
        <div className="error-text">{(progress.error as Error).message}</div>
      )}
      {progress.data && progress.data.length === 0 && (
        <div className="card muted">
          No quests started in this game yet.
        </div>
      )}
      {progress.data && progress.data.length > 0 && (
        <div className="col" style={{ gap: 8 }}>
          {progress.data.map((p) => (
            <div key={p.id} className="card col" style={{ gap: 4 }}>
              <div className="row" style={{ alignItems: 'baseline', gap: 8 }}>
                <strong><code>{p.questId}</code></strong>
                <span className="muted" style={{ fontSize: 12 }}>
                  started {new Date(p.startedAt).toLocaleDateString()}
                </span>
                <div className="spacer" />
                {p.completedAt
                  ? <span style={{ color: '#4caf50' }}>complete</span>
                  : <span className="muted">in progress</span>}
                <button
                  className="danger"
                  onClick={() => {
                    if (confirm(`Abandon ${p.questId}?`))
                      abandonMutation.mutate(p.questId);
                  }}
                  disabled={abandonMutation.isPending}
                >
                  Abandon
                </button>
              </div>
              <details>
                <summary className="muted" style={{ cursor: 'pointer', fontSize: 12 }}>
                  Step state (raw)
                </summary>
                <pre style={{
                  background: 'rgba(0,0,0,0.04)', padding: 8, borderRadius: 4,
                  fontSize: 12, overflowX: 'auto',
                }}>
                  {JSON.stringify(p.steps, null, 2)}
                </pre>
              </details>
            </div>
          ))}
        </div>
      )}

      <h3 style={{ margin: 0 }}>Available quests</h3>
      {definitions.isLoading && <div className="muted">Loading…</div>}
      {definitions.error && (
        <div className="error-text">{(definitions.error as Error).message}</div>
      )}
      {definitions.data && definitions.data.items.length === 0 && (
        <div className="card muted">
          No <code>QuestDefinition</code> envelopes exist for this game.
        </div>
      )}
      {definitions.data && definitions.data.items.length > 0 && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>Quest id</th>
                <th>Name</th>
                <th>Version</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {definitions.data.items.map((d) => {
                const started = startedIds.has(d.envelopeId);
                return (
                  <tr key={d.id}>
                    <td><code>{d.envelopeId}</code></td>
                    <td>{d.name ?? <span className="muted">—</span>}</td>
                    <td className="muted">v{d.version}</td>
                    <td>
                      <div className="row" style={{ gap: 4, justifyContent: 'flex-end' }}>
                        {started ? (
                          <span className="muted">already started</span>
                        ) : (
                          <button
                            onClick={() => startMutation.mutate(d.envelopeId)}
                            disabled={startMutation.isPending || !realGameId}
                          >
                            Start
                          </button>
                        )}
                      </div>
                    </td>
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
