import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { heartsApi } from '../api/heartsClient';
import type { HeartsTableSummary } from '../types/heartsTypes';

export function HeartsLobbyPage() {
  const navigate = useNavigate();
  const displayName = useAuthStore((s) => s.user?.displayName ?? 'Player');

  const [tables, setTables] = useState<HeartsTableSummary[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const refresh = useCallback(() => {
    heartsApi.tables().then(setTables).catch(() => setError('Could not load tables.'));
  }, []);

  useEffect(() => {
    refresh();
    const id = window.setInterval(refresh, 4000);
    return () => window.clearInterval(id);
  }, [refresh]);

  const create = useCallback(async (vsComputer: boolean) => {
    setBusy(true);
    setError(null);
    try {
      const { id } = await heartsApi.createTable({
        name: `${displayName}'s Hearts`, vsComputer, targetScore: 100, displayName,
      });
      navigate(`/shuffleup/hearts/table/${id}`);
    } catch {
      setError('Could not create a game.');
      setBusy(false);
    }
  }, [displayName, navigate]);

  return (
    <div className="su-wrap">
      <div className="su-header">
        <div className="su-title">Hearts</div>
        <button className="su-btn su-btn-secondary" onClick={() => navigate('/shuffleup')}>All games</button>
      </div>

      {error && <div className="su-error">{error}</div>}

      <div className="su-grid">
        <div className="su-panel">
          <h3>Play now</h3>
          <div className="su-row">
            <button className="su-btn" disabled={busy} onClick={() => create(true)}>Play vs computer</button>
            <button className="su-btn su-btn-secondary" disabled={busy} onClick={() => create(false)}>
              New multiplayer game
            </button>
          </div>
          <p className="su-muted" style={{ marginTop: 12 }}>
            Avoid hearts and the Queen of Spades. Pass three cards each hand, then take as
            few points as you can. Lowest score at 100 wins — unless someone shoots the moon.
          </p>
        </div>

        <div className="su-panel">
          <h3>Open games</h3>
          {tables.length === 0 && <p className="su-muted">No games waiting. Start one!</p>}
          {tables.map((t) => (
            <div className="su-table-row" key={t.id}>
              <div>
                <div style={{ fontWeight: 600 }}>{t.name}</div>
                <div className="su-muted">{t.seatsTaken}/4 seated · to {t.targetScore}</div>
              </div>
              <button className="su-btn" onClick={() => navigate(`/shuffleup/hearts/table/${t.id}`)}>Join</button>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
