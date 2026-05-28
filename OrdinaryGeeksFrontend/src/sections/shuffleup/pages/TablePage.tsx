import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { shuffleUpApi } from '../api/client';
import { useBlackjackHub } from '../hooks/useBlackjackHub';
import { CardRow } from '../components/CardView';
import type { SeatDto, TableState } from '../types/types';

export function TablePage() {
  const { tableId = '' } = useParams();
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);
  const myId = user?.id ?? '';
  const displayName = user?.displayName ?? 'Player';

  const [chips, setChips] = useState<number | null>(null);
  const onChips = useCallback((c: number) => setChips(c), []);
  const { state, error, connected, placeBet, hit, stand, double, split, leave } =
    useBlackjackHub(tableId, displayName, onChips);

  const [bet, setBet] = useState(10);
  const prevPhase = useRef<string | null>(null);

  useEffect(() => { void shuffleUpApi.wallet().then((w) => setChips(w.chips)).catch(() => {}); }, []);

  // Refetch the wallet whenever a round settles (authoritative balance fallback).
  useEffect(() => {
    if (state?.phase === 'Settled' && prevPhase.current !== 'Settled') {
      void shuffleUpApi.wallet().then((w) => setChips(w.chips)).catch(() => {});
    }
    prevPhase.current = state?.phase ?? null;
  }, [state?.phase]);

  const onLeave = useCallback(async () => { await leave(); navigate('/shuffleup/blackjack'); }, [leave, navigate]);

  if (!connected || !state) {
    return (
      <div className="su-wrap">
        <div className="su-header">
          <div className="su-title">ShuffleUp — Blackjack</div>
          <button className="su-btn su-btn-secondary" onClick={onLeave}>Back to lobby</button>
        </div>
        {error && <div className="su-error">{error}</div>}
        <p className="su-muted">Connecting to the table…</p>
      </div>
    );
  }

  const mySeat = state.seats.find((s) => s.userId === myId) ?? null;
  const myTurn = state.phase === 'PlayerTurns' && state.currentUserId === myId;
  const canBet = state.phase === 'Betting' && mySeat != null && mySeat.pendingBet === 0;

  return (
    <div className="su-wrap">
      <div className="su-header">
        <div>
          <div className="su-title">{state.name}</div>
          <div className="su-muted">{phaseLabel(state)}</div>
        </div>
        <div className="su-row">
          <span className="su-chips">{chips === null ? '…' : `${chips.toLocaleString()} chips`}</span>
          <button className="su-btn su-btn-secondary" onClick={onLeave}>Leave</button>
        </div>
      </div>

      {error && <div className="su-error">{error}</div>}

      <div className="su-felt">
        <div className="su-dealer">
          <div className="su-area-label">Dealer {state.dealer.holeHidden ? '' : `· ${state.dealer.value}`}</div>
          <CardRow cards={state.dealer.cards} />
        </div>

        <div className="su-seats">
          <div className="su-area-label">Players</div>
          {state.seats.map((seat) => (
            <SeatView
              key={seat.index}
              seat={seat}
              isYou={seat.userId === myId}
              isActiveSeat={state.phase === 'PlayerTurns' && seat.index === state.currentSeatIndex}
            />
          ))}
        </div>
      </div>

      {canBet && (
        <div className="su-actions">
          <span className="su-muted">Bet ({state.minBet}–{state.maxBet}):</span>
          <input
            className="su-input"
            type="number"
            min={state.minBet}
            max={state.maxBet}
            value={bet}
            onChange={(e) => setBet(Number(e.target.value))}
            style={{ width: 90 }}
          />
          <button
            className="su-btn"
            disabled={bet < state.minBet || bet > state.maxBet || (chips !== null && bet > chips)}
            onClick={() => placeBet(bet)}
          >
            Place bet
          </button>
        </div>
      )}

      {state.phase === 'Betting' && mySeat?.pendingBet ? (
        <div className="su-status su-muted">Bet placed: {mySeat.pendingBet}. Waiting for the deal…</div>
      ) : null}

      {myTurn && state.actions && (
        <div className="su-actions">
          <button className="su-btn" disabled={!state.actions.canHit} onClick={hit}>Hit</button>
          <button className="su-btn" disabled={!state.actions.canStand} onClick={stand}>Stand</button>
          <button className="su-btn su-btn-secondary" disabled={!state.actions.canDouble} onClick={double}>Double</button>
          <button className="su-btn su-btn-secondary" disabled={!state.actions.canSplit} onClick={split}>Split</button>
        </div>
      )}

      {state.phase === 'PlayerTurns' && !myTurn && (
        <div className="su-status su-muted">Waiting for other players…</div>
      )}

      {!mySeat && state.phase === 'Betting' && (
        <div className="su-status su-muted">Taking a seat…</div>
      )}
    </div>
  );
}

function phaseLabel(state: TableState): string {
  switch (state.phase) {
    case 'Betting': return 'Place your bets';
    case 'PlayerTurns': return 'In play';
    case 'DealerPlay': return 'Dealer playing';
    case 'Settled': return 'Round over — next round starting shortly';
    default: return '';
  }
}

function SeatView({ seat, isYou, isActiveSeat }: { seat: SeatDto; isYou: boolean; isActiveSeat: boolean }) {
  if (!seat.occupied) {
    return <div className="su-seat su-seat-empty"><div className="su-seat-name">Empty</div></div>;
  }
  return (
    <div className={`su-seat${isActiveSeat ? ' su-seat-active' : ''}`}>
      <div className={`su-seat-name${isYou ? ' su-seat-you' : ''}`}>
        {isYou ? 'You' : seat.displayName}{seat.isBot ? ' (CPU)' : ''}
      </div>
      {seat.hands.length === 0 && seat.pendingBet > 0 && (
        <div className="su-hand-meta su-muted">Bet {seat.pendingBet}</div>
      )}
      {seat.hands.map((hand, i) => (
        <div key={i} className={`su-hand${isActiveSeat && seat.activeHandIndex === i ? ' su-hand-active' : ''}`}>
          <CardRow cards={hand.cards} />
          <div className="su-hand-meta">
            <span>{hand.value}{hand.isSoft ? ' (soft)' : ''}</span>
            {hand.isBlackjack && <span> · Blackjack</span>}
            {hand.isDoubled && <span> · doubled</span>}
            {hand.outcome !== 'Pending' && (
              <span className={` su-outcome su-outcome-${hand.outcome}`}> · {hand.outcome}</span>
            )}
          </div>
        </div>
      ))}
    </div>
  );
}
