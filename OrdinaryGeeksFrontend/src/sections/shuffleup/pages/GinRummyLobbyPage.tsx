import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { ginRummyApi } from '../api/ginRummyClient';
import type { GinScoringMode, GinTableSummary } from '../types/ginRummyTypes';

export function GinRummyLobbyPage() {
  const navigate = useNavigate();
  const displayName = useAuthStore((s) => s.user?.displayName ?? 'Player');

  const [tables, setTables] = useState<GinTableSummary[]>([]);
  const [mode, setMode] = useState<GinScoringMode>('Match');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const refresh = useCallback(() => {
    ginRummyApi.tables().then(setTables).catch(() => setError('Could not load tables.'));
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
      const { id } = await ginRummyApi.createTable({
        name: `${displayName}'s Gin Rummy`, vsComputer, scoringMode: mode, targetScore: 100, displayName,
      });
      navigate(`/shuffleup/ginrummy/table/${id}`);
    } catch {
      setError('Could not create a game.');
      setBusy(false);
    }
  }, [displayName, mode, navigate]);

  return (
    <div className="su-wrap">
      <div className="su-header">
        <div className="su-title">Gin Rummy</div>
        <button className="su-btn su-btn-secondary" onClick={() => navigate('/shuffleup')}>All games</button>
      </div>

      {error && <div className="su-error">{error}</div>}

      <div className="su-grid">
        <div className="su-panel">
          <h3>Play now</h3>

          <div className="su-row" style={{ marginBottom: 12 }}>
            <button
              className={`su-btn ${mode === 'Match' ? '' : 'su-btn-secondary'}`}
              onClick={() => setMode('Match')}
            >
              Match to 100
            </button>
            <button
              className={`su-btn ${mode === 'SingleHand' ? '' : 'su-btn-secondary'}`}
              onClick={() => setMode('SingleHand')}
            >
              Single hand
            </button>
          </div>

          <div className="su-row">
            <button className="su-btn" disabled={busy} onClick={() => create(true)}>Play vs computer</button>
            <button className="su-btn su-btn-secondary" disabled={busy} onClick={() => create(false)}>
              New 2-player game
            </button>
          </div>

          <p className="su-muted" style={{ marginTop: 12 }}>
            Draw and discard to build runs and sets. Knock when your leftover "deadwood" is 10
            or less, or go gin with none. {mode === 'Match'
              ? 'First to 100 wins, with game and box bonuses.'
              : 'One hand decides the winner.'}
          </p>
        </div>

        <div className="su-panel">
          <h3>Open games</h3>
          {tables.length === 0 && <p className="su-muted">No games waiting. Start one!</p>}
          {tables.map((t) => (
            <div className="su-table-row" key={t.id}>
              <div>
                <div style={{ fontWeight: 600 }}>{t.name}</div>
                <div className="su-muted">
                  {t.seatsTaken}/2 seated · {t.scoringMode === 'Match' ? `to ${t.targetScore}` : 'single hand'}
                </div>
              </div>
              <button className="su-btn" onClick={() => navigate(`/shuffleup/ginrummy/table/${t.id}`)}>Join</button>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
