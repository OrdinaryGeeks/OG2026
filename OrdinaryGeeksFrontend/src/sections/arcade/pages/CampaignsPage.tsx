import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { campaignsApi, dataFilesApi, gamesApi } from '@arcade/api/endpoints';
import { useGameId } from '@arcade/hooks/useGameId';

/**
 * Per-game campaign progress. Workflow:
 *   1. Pick a game (slug → Guid via gamesApi.get).
 *   2. List of the player's in-progress campaigns for that game renders;
 *      each row shows current chapter, completion + acknowledgement state,
 *      and an Abandon button.
 *   3. Below it, a list of CampaignDefinition envelopes for the game lets
 *      the player Start one they haven't begun.
 *
 * <p>The campaign progress API is keyed on a Guid GameId — slug → Guid
 * resolution is the same pattern as the Leaderboards and Matchmaking pages.</p>
 */
export function CampaignsPage() {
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

  // Resolve slug → Guid.
  const { realGameId } = useGameId(gameSlug);

  const progress = useQuery({
    queryKey: ['arcade', 'campaigns', realGameId],
    queryFn: () => campaignsApi.list(realGameId!),
    enabled: !!realGameId,
  });

  // List the available CampaignDefinition envelopes for the chosen game.
  const definitions = useQuery({
    queryKey: ['arcade', 'datafiles', gameSlug, 'CampaignDefinition'],
    queryFn: () => dataFilesApi.list(gameSlug, { kind: 'CampaignDefinition' }),
    enabled: !!gameSlug,
  });

  const inProgressIds = useMemo(
    () => new Set(progress.data?.map((p) => p.campaignId) ?? []),
    [progress.data],
  );

  function invalidate() {
    void qc.invalidateQueries({ queryKey: ['arcade', 'campaigns', realGameId] });
  }

  const startMutation = useMutation({
    mutationFn: (campaignId: string) =>
      campaignsApi.start(realGameId!, campaignId),
    onSuccess: invalidate,
  });
  const abandonMutation = useMutation({
    mutationFn: (campaignId: string) =>
      campaignsApi.abandon(campaignId, realGameId!),
    onSuccess: invalidate,
  });
  const ackMutation = useMutation({
    mutationFn: (campaignId: string) =>
      campaignsApi.acknowledge(campaignId, realGameId!),
    onSuccess: invalidate,
  });

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row" style={{ alignItems: 'center' }}>
        <h2 style={{ margin: 0 }}>Campaigns</h2>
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
          You haven't started any campaigns in this game yet.
        </div>
      )}
      {progress.data && progress.data.length > 0 && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>Campaign</th>
                <th>Chapter</th>
                <th>State</th>
                <th>Updated</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {progress.data.map((p) => (
                <tr key={p.id}>
                  <td><code>{p.campaignId}</code></td>
                  <td className="muted"><code>{p.chapterId}</code></td>
                  <td>
                    {p.completedAt
                      ? <span style={{ color: '#4caf50' }}>complete</span>
                      : p.seenByPlayer
                        ? 'in progress'
                        : <span style={{ color: '#ff9800' }}>new chapter</span>}
                  </td>
                  <td className="muted">{new Date(p.updatedAt).toLocaleString()}</td>
                  <td>
                    <div className="row" style={{ gap: 4, justifyContent: 'flex-end' }}>
                      {!p.seenByPlayer && !p.completedAt && (
                        <button
                          onClick={() => ackMutation.mutate(p.campaignId)}
                          disabled={ackMutation.isPending}
                        >
                          Acknowledge
                        </button>
                      )}
                      <button
                        className="danger"
                        onClick={() => {
                          if (confirm(`Abandon ${p.campaignId}? All progress for this campaign is removed.`))
                            abandonMutation.mutate(p.campaignId);
                        }}
                        disabled={abandonMutation.isPending}
                      >
                        Abandon
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <h3 style={{ margin: 0 }}>Available campaigns</h3>
      {definitions.isLoading && <div className="muted">Loading…</div>}
      {definitions.error && (
        <div className="error-text">{(definitions.error as Error).message}</div>
      )}
      {definitions.data && definitions.data.items.length === 0 && (
        <div className="card muted">
          No <code>CampaignDefinition</code> envelopes exist for this game.
        </div>
      )}
      {definitions.data && definitions.data.items.length > 0 && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>Campaign id</th>
                <th>Name</th>
                <th>Version</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {definitions.data.items.map((d) => {
                const started = inProgressIds.has(d.envelopeId);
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
