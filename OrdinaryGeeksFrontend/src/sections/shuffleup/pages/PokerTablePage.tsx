import { useCallback, useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { usePokerHub } from '../hooks/usePokerHub';
import { CardView } from '../components/CardView';
import type { PokerSeat, PokerState } from '../types/pokerTypes';

export function PokerTablePage() {
  const { tableId = '' } = useParams();
  const navigate = useNavigate();
  const displayName = useAuthStore((s) => s.user?.displayName ?? 'Player');
  const myId = useAuthStore((s) => s.user?.id ?? '');

  const { state, error, connected, act, discard, startWithBots, leave } =
    usePokerHub(tableId, displayName);

  const [raiseTo, setRaiseTo] = useState(0);
  const [selected, setSelected] = useState<string[]>([]);

  const onLeave = useCallback(async () => { await leave(); navigate('/shuffleup/poker'); }, [leave, navigate]);

  const min = state?.yourActions?.minRaiseTo ?? 0;
  useEffect(() => { setRaiseTo(min); }, [min, state?.currentSeatIndex]);
  useEffect(() => { if (state?.phase !== 'Drawing') setSelected([]); }, [state?.phase, state?.currentSeatIndex]);

  if (!connected || !state) {
    return (
      <div className="su-wrap">
        <div className="su-header">
          <div className="su-title">Poker</div>
          <button className="su-btn su-btn-secondary" onClick={onLeave}>Back</button>
        </div>
        {error && <div className="su-error">{error}</div>}
        <p className="su-muted">Connecting to the game…</p>
      </div>
    );
  }

  const youSeat = state.youSeat;
  const mySeat = youSeat !== null ? state.seats[youSeat] : null;
  const myTurn = state.currentUserId === myId;
  const la = state.yourActions;
  const isLimit = state.structure === 'Limit';

  const toggleCard = (code: string) => {
    setSelected((cur) => cur.includes(code)
      ? cur.filter((c) => c !== code)
      : cur.length < state.drawDiscardMax ? [...cur, code] : cur);
  };

  return (
    <div className="su-wrap">
      <div className="su-header">
        <div>
          <div className="su-title">{state.name}</div>
          <div className="su-muted">{statusLine(state, myTurn)}</div>
        </div>
        <button className="su-btn su-btn-secondary" onClick={onLeave}>Leave</button>
      </div>

      {error && <div className="su-error">{error}</div>}

      <div className="su-felt">
        <div className="su-area-label">
          Pot {state.pot.toLocaleString()} · {state.streetLabel}
          {state.currentBet > 0 ? ` · bet ${state.currentBet}` : ''}
        </div>

        <div className="su-card-row" style={{ minHeight: 70, alignItems: 'center', marginBottom: 18 }}>
          {state.board.length === 0
            ? <span className="su-muted">{state.variant === 'Holdem' ? 'No community cards yet.' : 'Five-Card Draw'}</span>
            : state.board.map((c, i) => <CardView key={`${c}-${i}`} code={c} />)}
        </div>

        <div className="su-sp-seats">
          {state.seats.map((seat) => (
            <SeatCard
              key={seat.index}
              seat={seat}
              isYou={seat.index === youSeat}
              isTurn={seat.index === state.currentSeatIndex}
              isWinner={seat.index === state.winningSeatIndex}
            />
          ))}
        </div>
      </div>

      {state.phase === 'WaitingForPlayers' && (
        <div className="su-status">
          <p className="su-muted">Waiting for players ({state.seats.filter((s) => s.occupied).length}/{state.seats.length})…</p>
          {youSeat === 0 && (
            <button className="su-btn" onClick={startWithBots}>Start now (fill with bots)</button>
          )}
        </div>
      )}

      {state.phase === 'Betting' && myTurn && la && (
        <div className="su-actions">
          {la.canFold && <button className="su-btn su-btn-secondary" onClick={() => act('Fold')}>Fold</button>}
          {la.canCheck && <button className="su-btn" onClick={() => act('Check')}>Check</button>}
          {la.canCall && <button className="su-btn" onClick={() => act('Call')}>Call {state.toCall}</button>}
          {(la.canBet || la.canRaise) && (
            isLimit ? (
              <button className="su-btn" onClick={() => act(la.canBet ? 'Bet' : 'Raise', la.minRaiseTo)}>
                {la.canBet ? 'Bet' : 'Raise'} {la.minRaiseTo}
              </button>
            ) : (
              <span className="su-row">
                <input
                  className="su-input"
                  type="number"
                  min={la.minRaiseTo}
                  max={la.maxRaiseTo}
                  value={raiseTo}
                  onChange={(e) => setRaiseTo(Number(e.target.value))}
                  style={{ width: 90 }}
                />
                <input
                  type="range"
                  min={la.minRaiseTo}
                  max={la.maxRaiseTo}
                  value={Math.min(Math.max(raiseTo, la.minRaiseTo), la.maxRaiseTo)}
                  onChange={(e) => setRaiseTo(Number(e.target.value))}
                />
                <button
                  className="su-btn"
                  onClick={() => act(la.canBet ? 'Bet' : 'Raise', Math.min(Math.max(raiseTo, la.minRaiseTo), la.maxRaiseTo))}
                >
                  {la.canBet ? 'Bet' : 'Raise to'} {Math.min(Math.max(raiseTo, la.minRaiseTo), la.maxRaiseTo)}
                </button>
                <button className="su-btn su-btn-secondary" onClick={() => act(la.canBet ? 'Bet' : 'Raise', la.maxRaiseTo)}>
                  All-in {la.maxRaiseTo}
                </button>
              </span>
            )
          )}
        </div>
      )}

      {state.phase === 'Drawing' && myTurn && (
        <div className="su-actions">
          <span className="su-muted">Select up to {state.drawDiscardMax} cards to replace, then draw.</span>
          <button className="su-btn" onClick={() => { discard(selected); setSelected([]); }}>
            {selected.length === 0 ? 'Stand pat' : `Draw ${selected.length}`}
          </button>
        </div>
      )}

      {(state.phase === 'HandComplete' || state.phase === 'GameOver') && state.lastHand && (
        <HandResult state={state} youSeat={youSeat} />
      )}

      {state.phase === 'GameOver' && (
        <div className="su-status">
          <h3 className={state.winningSeatIndex === youSeat ? 'su-outcome-Win' : 'su-outcome-Lose'}>
            {state.winningSeatIndex === youSeat ? 'You win the game!' : 'Game over.'}
          </h3>
          <button className="su-btn" onClick={onLeave}>Back to lobby</button>
        </div>
      )}

      {mySeat?.cards && (
        <div className="su-sp-hand">
          <div className="su-area-label">
            Your hand{mySeat.folded ? ' · folded' : ''}{mySeat.allIn ? ' · all-in' : ''} · stack {mySeat.stack.toLocaleString()}
          </div>
          <div className="su-card-row">
            {mySeat.cards.map((code, i) => {
              const selectable = state.phase === 'Drawing' && myTurn;
              const isSel = selected.includes(code);
              return (
                <button
                  key={`${code}-${i}`}
                  className={`su-sp-handcard${selectable ? ' su-sp-legal' : ''}${isSel ? ' su-sp-selected' : ''}`}
                  disabled={!selectable}
                  onClick={() => selectable && toggleCard(code)}
                >
                  <CardView code={code} />
                </button>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}

function statusLine(state: PokerState, myTurn: boolean): string {
  switch (state.phase) {
    case 'WaitingForPlayers': return 'Waiting for players';
    case 'Betting': return `${myTurn ? 'Your turn' : 'Betting'} · ${state.streetLabel}`;
    case 'Drawing': return myTurn ? 'Your turn to draw' : 'Players are drawing…';
    case 'Showdown':
    case 'HandComplete': return 'Showdown';
    case 'GameOver': return 'Game over';
    default: return '';
  }
}

function SeatCard({ seat, isYou, isTurn, isWinner }: {
  seat: PokerSeat; isYou: boolean; isTurn: boolean; isWinner: boolean;
}) {
  if (!seat.occupied) {
    return <div className="su-seat su-seat-empty"><div className="su-seat-name">Empty</div></div>;
  }
  return (
    <div className={`su-seat${isTurn ? ' su-seat-active' : ''}`} style={seat.folded ? { opacity: 0.5 } : undefined}>
      <div className={`su-seat-name${isYou ? ' su-seat-you' : ''}`}>
        {isYou ? 'You' : seat.displayName}{seat.isBot ? ' (CPU)' : ''}{seat.isButton ? ' · D' : ''}
        {isWinner ? ' 🏆' : ''}
      </div>
      <div className="su-hand-meta su-chips">{seat.stack.toLocaleString()} chips</div>
      <div className="su-hand-meta su-muted">
        {seat.folded ? 'Folded' : seat.allIn ? 'All-in' : seat.committedThisRound > 0 ? `Bet ${seat.committedThisRound}` : 'In'}
      </div>
      {seat.cards && !isYou && (
        <div className="su-card-row" style={{ marginTop: 6 }}>
          {seat.cards.map((c, i) => <CardView key={`${c}-${i}`} code={c} />)}
        </div>
      )}
      {seat.handLabel && <div className="su-hand-meta su-outcome-Win">{seat.handLabel}</div>}
    </div>
  );
}

function HandResult({ state, youSeat }: { state: PokerState; youSeat: number | null }) {
  const summary = state.lastHand!;
  return (
    <div className="su-status">
      <div className="su-area-label">Hand result · pot {summary.pot.toLocaleString()}</div>
      {summary.seats
        .filter((r) => r.won || r.showedDown)
        .map((r) => {
          const seat = state.seats[r.seat];
          const who = r.seat === youSeat ? 'You' : seat.displayName;
          return (
            <div key={r.seat} className={r.won ? 'su-outcome-Win' : 'su-muted'}>
              {who}: {r.handLabel ?? (r.won ? 'wins' : '')}{' '}
              <span className={r.netChips >= 0 ? 'su-outcome-Win' : 'su-outcome-Lose'}>
                {r.netChips >= 0 ? '+' : ''}{r.netChips}
              </span>
            </div>
          );
        })}
      {state.phase === 'HandComplete' && <p className="su-muted">Next hand starting…</p>}
    </div>
  );
}
