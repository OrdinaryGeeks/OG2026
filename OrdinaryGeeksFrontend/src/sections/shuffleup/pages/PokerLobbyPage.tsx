import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { shuffleUpApi } from '../api/client';
import { pokerApi } from '../api/pokerClient';
import type {
  BettingStructure, ChipModel, CreatePokerTableRequest, PokerTableSummary, PokerVariant,
} from '../types/pokerTypes';

const VARIANT_LABEL: Record<PokerVariant, string> = {
  Holdem: "Texas Hold'em",
  FiveCardDraw: 'Five-Card Draw',
};

export function PokerLobbyPage() {
  const navigate = useNavigate();
  const displayName = useAuthStore((s) => s.user?.displayName ?? 'Player');

  const [tables, setTables] = useState<PokerTableSummary[]>([]);
  const [chips, setChips] = useState<number | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Create-table options.
  const [variant, setVariant] = useState<PokerVariant>('Holdem');
  const [structure, setStructure] = useState<BettingStructure>('NoLimit');
  const [chipModel, setChipModel] = useState<ChipModel>('WalletBuyIn');
  const [botCount, setBotCount] = useState(3);
  const [buyIn, setBuyIn] = useState(400);

  const refresh = useCallback(() => {
    pokerApi.tables().then(setTables).catch(() => setError('Could not load tables.'));
    shuffleUpApi.wallet().then((w) => setChips(w.chips)).catch(() => {});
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
      const req: CreatePokerTableRequest = {
        name: `${displayName}'s ${VARIANT_LABEL[variant]}`,
        variant, structure, chipModel,
        vsComputer,
        botCount,
        maxSeats: 6,
        smallBlind: Math.max(1, Math.floor(buyIn / 80)),
        bigBlind: Math.max(2, Math.floor(buyIn / 40)),
        buyIn,
        displayName,
      };
      const { id } = await pokerApi.createTable(req);
      navigate(`/shuffleup/poker/table/${id}`);
    } catch {
      setError('Could not create a game (check your chip balance for the buy-in).');
      setBusy(false);
    }
  }, [displayName, variant, structure, chipModel, botCount, buyIn, navigate]);

  return (
    <div className="su-wrap">
      <div className="su-header">
        <div className="su-title">Poker</div>
        <div className="su-row">
          <span className="su-chips">{chips === null ? '…' : `${chips.toLocaleString()} chips`}</span>
          <button className="su-btn su-btn-secondary" onClick={() => navigate('/shuffleup')}>All games</button>
        </div>
      </div>

      {error && <div className="su-error">{error}</div>}

      <div className="su-grid">
        <div className="su-panel">
          <h3>New game</h3>

          <div className="su-row">
            <label className="su-area-label" style={{ minWidth: 90 }}>Style</label>
            <select className="su-select" value={variant} onChange={(e) => setVariant(e.target.value as PokerVariant)}>
              <option value="Holdem">Texas Hold'em</option>
              <option value="FiveCardDraw">Five-Card Draw</option>
            </select>
          </div>

          <div className="su-row">
            <label className="su-area-label" style={{ minWidth: 90 }}>Betting</label>
            <select className="su-select" value={structure} onChange={(e) => setStructure(e.target.value as BettingStructure)}>
              <option value="NoLimit">No-Limit</option>
              <option value="Limit">Limit</option>
            </select>
          </div>

          <div className="su-row">
            <label className="su-area-label" style={{ minWidth: 90 }}>Chips</label>
            <select className="su-select" value={chipModel} onChange={(e) => setChipModel(e.target.value as ChipModel)}>
              <option value="WalletBuyIn">Wallet buy-in</option>
              <option value="FixedStack">Fixed stacks</option>
            </select>
          </div>

          <div className="su-row">
            <label className="su-area-label" style={{ minWidth: 90 }}>Buy-in</label>
            <select className="su-select" value={buyIn} onChange={(e) => setBuyIn(Number(e.target.value))}>
              {[200, 400, 800, 1600].map((v) => <option key={v} value={v}>{v} chips</option>)}
            </select>
          </div>

          <div className="su-row">
            <label className="su-area-label" style={{ minWidth: 90 }}>Opponents</label>
            <select className="su-select" value={botCount} onChange={(e) => setBotCount(Number(e.target.value))}>
              {[1, 2, 3, 4, 5].map((v) => <option key={v} value={v}>{v} {v === 1 ? 'bot' : 'bots'}</option>)}
            </select>
          </div>

          <div className="su-row" style={{ marginTop: 14 }}>
            <button className="su-btn" disabled={busy} onClick={() => create(true)}>Play vs computer</button>
            <button className="su-btn su-btn-secondary" disabled={busy} onClick={() => create(false)}>
              New multiplayer game
            </button>
          </div>
          <p className="su-muted" style={{ marginTop: 12 }}>
            {chipModel === 'WalletBuyIn'
              ? 'A buy-in is taken from your wallet; your remaining stack is returned when you leave.'
              : 'Every seat starts with an equal play stack; your wallet is untouched.'}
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
                  {VARIANT_LABEL[t.variant]} · {t.structure === 'NoLimit' ? 'No-Limit' : 'Limit'} ·{' '}
                  {t.seatsTaken}/{t.maxSeats} seated · {t.smallBlind}/{t.bigBlind} blinds
                </div>
              </div>
              <button className="su-btn" onClick={() => navigate(`/shuffleup/poker/table/${t.id}`)}>Join</button>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
