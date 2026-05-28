import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { shuffleUpApi } from '../api/client';
import type { HandResultDto, LeaderboardEntry, TableSummary } from '../types/types';

export function LobbyPage() {
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);
  const displayName = user?.displayName ?? 'Player';

  const [chips, setChips] = useState<number | null>(null);
  const [tables, setTables] = useState<TableSummary[]>([]);
  const [history, setHistory] = useState<HandResultDto[]>([]);
  const [board, setBoard] = useState<LeaderboardEntry[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const refresh = useCallback(async () => {
    try {
      const [w, t, h, b] = await Promise.all([
        shuffleUpApi.wallet(),
        shuffleUpApi.tables(),
        shuffleUpApi.history(),
        shuffleUpApi.leaderboard(),
      ]);
      setChips(w.chips);
      setTables(t);
      setHistory(h);
      setBoard(b);
    } catch {
      setError('Could not load the lobby.');
    }
  }, []);

  useEffect(() => {
    void refresh();
    const id = window.setInterval(() => { void shuffleUpApi.tables().then(setTables).catch(() => {}); }, 4000);
    return () => window.clearInterval(id);
  }, [refresh]);

  const create = useCallback(async (vsComputer: boolean) => {
    setBusy(true);
    setError(null);
    try {
      const { id } = await shuffleUpApi.createTable({
        name: vsComputer ? `${displayName}'s table` : `${displayName}'s multiplayer table`,
        vsComputer,
        botCount: vsComputer ? 2 : 1,
        maxSeats: vsComputer ? 3 : 5,
        minBet: 10,
        maxBet: 500,
        displayName,
      });
      navigate(`/shuffleup/blackjack/table/${id}`);
    } catch {
      setError('Could not create a table.');
      setBusy(false);
    }
  }, [displayName, navigate]);

  return (
    <div className="su-wrap">
      <div className="su-header">
        <div className="su-title">ShuffleUp — Blackjack</div>
        <div className="su-row">
          <span className="su-chips">{chips === null ? '…' : `${chips.toLocaleString()} chips`}</span>
          <button className="su-btn su-btn-secondary" onClick={() => navigate('/shuffleup')}>All games</button>
        </div>
      </div>

      {error && <div className="su-error">{error}</div>}

      <div className="su-grid">
        <div className="su-panel">
          <h3>Play now</h3>
          <div className="su-row">
            <button className="su-btn" disabled={busy} onClick={() => create(true)}>
              Play vs computer
            </button>
            <button className="su-btn su-btn-secondary" disabled={busy} onClick={() => create(false)}>
              New multiplayer table
            </button>
          </div>
          <p className="su-muted" style={{ marginTop: 12 }}>
            Single-player fills the table with computer opponents. Multiplayer tables
            appear below for others to join.
          </p>
        </div>

        <div className="su-panel">
          <h3>Open tables</h3>
          {tables.length === 0 && <p className="su-muted">No open multiplayer tables. Start one!</p>}
          {tables.map((t) => (
            <div className="su-table-row" key={t.id}>
              <div>
                <div style={{ fontWeight: 600 }}>{t.name}</div>
                <div className="su-muted">
                  {t.seatsTaken}/{t.maxSeats} seated · bet {t.minBet}–{t.maxBet}
                </div>
              </div>
              <button className="su-btn" onClick={() => navigate(`/shuffleup/blackjack/table/${t.id}`)}>
                Join
              </button>
            </div>
          ))}
        </div>

        <div className="su-panel">
          <h3>Your recent hands</h3>
          {history.length === 0 && <p className="su-muted">No hands played yet.</p>}
          {history.slice(0, 8).map((h) => (
            <div className="su-row" key={h.id} style={{ justifyContent: 'space-between' }}>
              <span className={`su-outcome su-outcome-${h.outcome}`}>{h.outcome}</span>
              <span className={h.netChips >= 0 ? 'su-outcome-Win' : 'su-outcome-Lose'}>
                {h.netChips >= 0 ? '+' : ''}{h.netChips}
              </span>
            </div>
          ))}
        </div>

        <div className="su-panel">
          <h3>Leaderboard</h3>
          {board.map((e, i) => (
            <div className="su-row" key={e.userId} style={{ justifyContent: 'space-between' }}>
              <span>{i + 1}. {e.userId === user?.id ? 'You' : `${e.userId.slice(0, 6)}…`}</span>
              <span className="su-chips">{e.chips.toLocaleString()}</span>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
