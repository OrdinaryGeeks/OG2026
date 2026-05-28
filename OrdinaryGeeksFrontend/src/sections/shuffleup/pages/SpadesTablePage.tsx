import { useCallback } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { useSpadesHub } from '../hooks/useSpadesHub';
import { CardView } from '../components/CardView';
import type { SpadesSeat, SpadesState } from '../types/spadesTypes';

export function SpadesTablePage() {
  const { tableId = '' } = useParams();
  const navigate = useNavigate();
  const displayName = useAuthStore((s) => s.user?.displayName ?? 'Player');
  const myId = useAuthStore((s) => s.user?.id ?? '');

  const { state, error, connected, placeBid, playCard, startWithBots, leave } =
    useSpadesHub(tableId, displayName);

  const onLeave = useCallback(async () => { await leave(); navigate('/shuffleup/spades'); }, [leave, navigate]);

  if (!connected || !state) {
    return (
      <div className="su-wrap">
        <div className="su-header">
          <div className="su-title">Spades</div>
          <button className="su-btn su-btn-secondary" onClick={onLeave}>Back</button>
        </div>
        {error && <div className="su-error">{error}</div>}
        <p className="su-muted">Connecting to the game…</p>
      </div>
    );
  }

  const youSeat = state.youSeat;
  const myTeam = youSeat !== null ? youSeat % 2 : 0;
  const oppTeam = 1 - myTeam;
  const mySeat = youSeat !== null ? state.seats[youSeat] : null;
  const myTurn = state.currentUserId === myId;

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

      <div className="su-sp-score">
        <div className="su-sp-score-team">
          <div className="su-area-label">Your team</div>
          <div className="su-sp-score-num">{state.scores[myTeam]}</div>
          <div className="su-muted">bags {state.bags[myTeam]}</div>
        </div>
        <div className="su-sp-score-vs">to {state.targetScore}</div>
        <div className="su-sp-score-team">
          <div className="su-area-label">Opponents</div>
          <div className="su-sp-score-num">{state.scores[oppTeam]}</div>
          <div className="su-muted">bags {state.bags[oppTeam]}</div>
        </div>
      </div>

      <div className="su-sp-seats">
        {state.seats.map((seat) => (
          <SeatCard
            key={seat.index}
            seat={seat}
            isYou={seat.index === youSeat}
            isTurn={seat.index === state.currentSeatIndex}
          />
        ))}
      </div>

      <div className="su-felt su-sp-trick">
        <div className="su-area-label">Current trick</div>
        {state.currentTrick.length === 0 && <p className="su-muted">No cards played yet.</p>}
        <div className="su-card-row">
          {state.currentTrick.map((p) => (
            <div key={p.seat} className="su-sp-play">
              <CardView code={p.card} />
              <div className="su-muted">{state.seats[p.seat].displayName}</div>
            </div>
          ))}
        </div>
      </div>

      {state.phase === 'WaitingForPlayers' && (
        <div className="su-status">
          <p className="su-muted">Waiting for players ({state.seats.filter((s) => s.occupied).length}/4)…</p>
          {youSeat === 0 && (
            <button className="su-btn" onClick={startWithBots}>Start now (fill with bots)</button>
          )}
        </div>
      )}

      {state.phase === 'Bidding' && myTurn && (
        <div className="su-actions">
          <span className="su-muted">Your bid:</span>
          {Array.from({ length: 14 }, (_, b) => b).map((b) => (
            <button key={b} className="su-btn" onClick={() => placeBid(b)}>{b === 0 ? 'Nil' : b}</button>
          ))}
        </div>
      )}

      {state.phase === 'GameOver' && (
        <div className="su-status">
          <h3 className={state.winningTeam === myTeam ? 'su-outcome-Win' : 'su-outcome-Lose'}>
            {state.winningTeam === myTeam ? 'Your team wins!' : 'Your team lost.'}
          </h3>
          <button className="su-btn" onClick={onLeave}>Back to lobby</button>
        </div>
      )}

      {state.phase === 'HandComplete' && state.lastHand && (
        <div className="su-status">
          <div className="su-area-label">Hand result</div>
          {state.lastHand.map((r) => (
            <div key={r.team} className={r.team === myTeam ? '' : 'su-muted'}>
              {r.team === myTeam ? 'You' : 'Opponents'}: bid {r.bid}, took {r.tricks} →{' '}
              <span className={r.delta >= 0 ? 'su-outcome-Win' : 'su-outcome-Lose'}>
                {r.delta >= 0 ? '+' : ''}{r.delta}
              </span>
            </div>
          ))}
          <p className="su-muted">Next hand starting…</p>
        </div>
      )}

      {mySeat?.hand && (
        <div className="su-sp-hand">
          <div className="su-area-label">Your hand{mySeat.bid !== null ? ` · bid ${mySeat.bid === 0 ? 'Nil' : mySeat.bid}` : ''}</div>
          <div className="su-card-row">
            {mySeat.hand.map((code) => {
              const legal = state.phase === 'Playing' && myTurn && (mySeat.legalCards?.includes(code) ?? false);
              return (
                <button
                  key={code}
                  className={`su-sp-handcard${legal ? ' su-sp-legal' : ''}`}
                  disabled={!legal}
                  onClick={() => playCard(code)}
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

function statusLine(state: SpadesState, myTurn: boolean): string {
  switch (state.phase) {
    case 'WaitingForPlayers': return 'Waiting for players';
    case 'Bidding': return myTurn ? 'Your turn to bid' : 'Bidding…';
    case 'Playing':
      return `${myTurn ? 'Your turn' : 'Playing'} · trick ${state.trickNumber + 1}/13${state.spadesBroken ? ' · spades broken' : ''}`;
    case 'HandComplete': return 'Hand complete';
    case 'GameOver': return 'Game over';
    default: return '';
  }
}

function SeatCard({ seat, isYou, isTurn }: { seat: SpadesSeat; isYou: boolean; isTurn: boolean }) {
  if (!seat.occupied) {
    return <div className="su-seat su-seat-empty"><div className="su-seat-name">Empty</div></div>;
  }
  const bid = seat.bid === null ? '—' : seat.bid === 0 ? 'Nil' : String(seat.bid);
  return (
    <div className={`su-seat${isTurn ? ' su-seat-active' : ''}`}>
      <div className={`su-seat-name${isYou ? ' su-seat-you' : ''}`}>
        {isYou ? 'You' : seat.displayName}{seat.isBot ? ' (CPU)' : ''}{seat.isDealer ? ' · D' : ''}
      </div>
      <div className="su-hand-meta">Team {seat.team === 0 ? 'A' : 'B'}</div>
      <div className="su-hand-meta">bid {bid} · won {seat.tricksWon}</div>
      <div className="su-hand-meta su-muted">{seat.cardCount} cards</div>
    </div>
  );
}
