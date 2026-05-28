import { useCallback, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { useGinRummyHub } from '../hooks/useGinRummyHub';
import { CardView } from '../components/CardView';
import type { GinSeat, GinState } from '../types/ginRummyTypes';

export function GinRummyTablePage() {
  const { tableId = '' } = useParams();
  const navigate = useNavigate();
  const displayName = useAuthStore((s) => s.user?.displayName ?? 'Player');
  const myId = useAuthStore((s) => s.user?.id ?? '');

  const {
    state, error, connected,
    takeUpcard, passUpcard, drawStock, drawDiscard, discard, startWithBots, leave,
  } = useGinRummyHub(tableId, displayName);
  const [knock, setKnock] = useState(false);

  const onLeave = useCallback(async () => { await leave(); navigate('/shuffleup/ginrummy'); }, [leave, navigate]);

  if (!connected || !state) {
    return (
      <div className="su-wrap">
        <div className="su-header">
          <div className="su-title">Gin Rummy</div>
          <button className="su-btn su-btn-secondary" onClick={onLeave}>Back</button>
        </div>
        {error && <div className="su-error">{error}</div>}
        <p className="su-muted">Connecting to the table…</p>
      </div>
    );
  }

  const youSeat = state.youSeat;
  const mySeat = youSeat !== null ? state.seats[youSeat] : null;
  const myTurn = state.currentUserId === myId;
  const deadwoodSet = new Set(state.yourDeadwood ?? []);

  const drawStep = state.phase === 'Playing' && myTurn && mySeat != null && !mySeat.hasDrawn;
  const discardStep = state.phase === 'Playing' && myTurn && mySeat != null && mySeat.hasDrawn;
  const upcardStep = state.phase === 'UpcardDecision' && myTurn;

  const onDiscard = (code: string) => discard(code, knock && state.canKnock);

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

      <div className="su-sp-seats">
        {state.seats.map((seat) => (
          <SeatCard
            key={seat.index}
            seat={seat}
            isYou={seat.index === youSeat}
            isTurn={seat.index === state.currentSeatIndex}
            matchMode={state.scoringMode === 'Match'}
          />
        ))}
      </div>

      <div className="su-felt su-sp-trick">
        <div className="su-area-label">Table</div>
        <div className="su-row" style={{ alignItems: 'center', gap: 24 }}>
          <div className="su-sp-play">
            <CardView code="??" />
            <div className="su-muted">Stock · {state.stockCount}</div>
          </div>
          <div className="su-sp-play">
            {state.discardTop ? <CardView code={state.discardTop} /> : <div className="su-card su-card-empty" />}
            <div className="su-muted">Discard</div>
          </div>
          {state.yourDeadwoodValue !== null && (
            <div className="su-muted">Your deadwood: <strong>{state.yourDeadwoodValue}</strong></div>
          )}
        </div>
      </div>

      {state.phase === 'WaitingForPlayers' && (
        <div className="su-status">
          <p className="su-muted">Waiting for a player ({state.seats.filter((s) => s.occupied).length}/2)…</p>
          {youSeat === 0 && <button className="su-btn" onClick={startWithBots}>Play vs computer</button>}
        </div>
      )}

      {upcardStep && state.discardTop && (
        <div className="su-status">
          <div className="su-area-label">Take the upcard?</div>
          <div className="su-row">
            <button className="su-btn" onClick={takeUpcard}>Take {state.discardTop}</button>
            <button className="su-btn su-btn-secondary" onClick={passUpcard}>Pass</button>
          </div>
        </div>
      )}

      {drawStep && (
        <div className="su-status">
          <div className="su-area-label">Draw a card</div>
          <div className="su-row">
            <button className="su-btn" onClick={drawStock}>Draw from stock</button>
            {state.discardTop && (
              <button className="su-btn su-btn-secondary" onClick={drawDiscard}>Take {state.discardTop}</button>
            )}
          </div>
        </div>
      )}

      {discardStep && (
        <div className="su-status">
          <div className="su-area-label">Discard a card{knock && state.canKnock ? ' to knock' : ''}</div>
          <label className="su-row" style={{ gap: 8, opacity: state.canKnock ? 1 : 0.5 }}>
            <input
              type="checkbox"
              disabled={!state.canKnock}
              checked={knock && state.canKnock}
              onChange={(e) => setKnock(e.target.checked)}
            />
            Knock / Gin {state.canKnock ? '(you can knock)' : '(deadwood over 10)'}
          </label>
        </div>
      )}

      {state.phase === 'RoundComplete' && state.lastRound && (
        <RoundSummary state={state} />
      )}

      {state.phase === 'GameOver' && (
        <div className="su-status">
          <h3 className={state.winningSeat === youSeat ? 'su-outcome-Win' : 'su-outcome-Lose'}>
            {state.winningSeat === youSeat ? 'You win!' : `${state.seats[state.winningSeat ?? 0].displayName} wins`}
          </h3>
          {state.lastRound && <RoundSummary state={state} />}
          <button className="su-btn" onClick={onLeave}>Back to lobby</button>
        </div>
      )}

      {mySeat?.hand && (
        <div className="su-sp-hand">
          <div className="su-area-label">
            Your hand{state.yourMelds && state.yourMelds.length > 0 ? ` · melds: ${state.yourMelds.map((m) => m.join(' ')).join('  |  ')}` : ''}
          </div>
          <div className="su-card-row">
            {mySeat.hand.map((code) => {
              const isDeadwood = deadwoodSet.has(code);
              return (
                <button
                  key={code}
                  className={`su-sp-handcard${discardStep ? ' su-sp-legal' : ''}${isDeadwood ? ' su-gin-deadwood' : ' su-gin-meld'}`}
                  disabled={!discardStep}
                  onClick={() => onDiscard(code)}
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

function statusLine(state: GinState, myTurn: boolean): string {
  switch (state.phase) {
    case 'WaitingForPlayers': return 'Waiting for a player';
    case 'UpcardDecision': return myTurn ? 'Your call: take the upcard or pass' : 'Opponent is deciding on the upcard';
    case 'Playing': return myTurn ? 'Your turn' : "Opponent's turn";
    case 'RoundComplete': return 'Round complete';
    case 'GameOver': return 'Game over';
    default: return '';
  }
}

function SeatCard({ seat, isYou, isTurn, matchMode }:
  { seat: GinSeat; isYou: boolean; isTurn: boolean; matchMode: boolean }) {
  if (!seat.occupied) {
    return <div className="su-seat su-seat-empty"><div className="su-seat-name">Empty</div></div>;
  }
  return (
    <div className={`su-seat${isTurn ? ' su-seat-active' : ''}`}>
      <div className={`su-seat-name${isYou ? ' su-seat-you' : ''}`}>
        {isYou ? 'You' : seat.displayName}{seat.isBot ? ' (CPU)' : ''}
      </div>
      {matchMode && <div className="su-hand-meta">score {seat.score}</div>}
      <div className="su-hand-meta">{seat.cardCount} cards</div>
      {matchMode && <div className="su-hand-meta su-muted">{seat.roundsWon} rounds won</div>}
    </div>
  );
}

function RoundSummary({ state }: { state: GinState }) {
  const r = state.lastRound!;
  const headline = r.wash
    ? 'Washed out — stock exhausted, no score.'
    : r.gin ? `Gin! +${r.points}`
    : r.undercut ? `Undercut! +${r.points}`
    : `Knock — +${r.points}`;

  return (
    <div className="su-status">
      <div className="su-area-label">Round result</div>
      <div className={r.winnerSeat === state.youSeat ? 'su-outcome-Win' : 'su-outcome-Lose'}>{headline}</div>
      {r.seats.map((s) => (
        <div key={s.seat} style={{ marginTop: 6 }}>
          <span className={s.seat === state.youSeat ? '' : 'su-muted'}>
            {s.seat === state.youSeat ? 'You' : state.seats[s.seat].displayName}
          </span>
          {' '}· deadwood {s.deadwood}
          {s.melds.length > 0 && <span className="su-muted"> · melds: {s.melds.map((m) => m.join(' ')).join(' | ')}</span>}
          {s.deadwoodCards.length > 0 && <span className="su-muted"> · left: {s.deadwoodCards.join(' ')}</span>}
        </div>
      ))}
      {state.phase === 'RoundComplete' && <p className="su-muted" style={{ marginTop: 8 }}>Next round starting…</p>}
    </div>
  );
}
