import { useCallback, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import { useHeartsHub } from '../hooks/useHeartsHub';
import { CardView } from '../components/CardView';
import type { HeartsSeat, HeartsState } from '../types/heartsTypes';

export function HeartsTablePage() {
  const { tableId = '' } = useParams();
  const navigate = useNavigate();
  const displayName = useAuthStore((s) => s.user?.displayName ?? 'Player');
  const myId = useAuthStore((s) => s.user?.id ?? '');

  const { state, error, connected, passCards, playCard, startWithBots, leave } =
    useHeartsHub(tableId, displayName);
  const [selected, setSelected] = useState<string[]>([]);

  const onLeave = useCallback(async () => { await leave(); navigate('/shuffleup/hearts'); }, [leave, navigate]);

  const toggle = (code: string) =>
    setSelected((cur) => cur.includes(code) ? cur.filter((c) => c !== code) : cur.length < 3 ? [...cur, code] : cur);

  const submitPass = async () => { await passCards(selected); setSelected([]); };

  if (!connected || !state) {
    return (
      <div className="su-wrap">
        <div className="su-header">
          <div className="su-title">Hearts</div>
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
  const passing = state.phase === 'Passing' && mySeat != null && !mySeat.hasPassed;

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
            isTurn={state.phase === 'Playing' && seat.index === state.currentSeatIndex}
            passing={state.phase === 'Passing'}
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
          {youSeat === 0 && <button className="su-btn" onClick={startWithBots}>Start now (fill with bots)</button>}
        </div>
      )}

      {passing && (
        <div className="su-status">
          <div className="su-area-label">Pass 3 cards {directionText(state.passDirection)} ({selected.length}/3)</div>
          <button className="su-btn" disabled={selected.length !== 3} onClick={submitPass}>Pass cards</button>
        </div>
      )}

      {state.phase === 'Passing' && mySeat?.hasPassed && (
        <div className="su-status su-muted">Cards passed. Waiting for the others…</div>
      )}

      {state.phase === 'GameOver' && (
        <div className="su-status">
          <h3 className={state.winningSeat === youSeat ? 'su-outcome-Win' : 'su-outcome-Lose'}>
            {state.winningSeat === youSeat ? 'You win!' : `${state.seats[state.winningSeat ?? 0].displayName} wins`}
          </h3>
          <button className="su-btn" onClick={onLeave}>Back to lobby</button>
        </div>
      )}

      {state.phase === 'HandComplete' && state.lastHand && (
        <div className="su-status">
          <div className="su-area-label">Hand result</div>
          {state.lastHand.moonSeat !== null && (
            <div className="su-outcome-Win">
              {state.seats[state.lastHand.moonSeat].displayName} shot the moon!
            </div>
          )}
          {state.lastHand.seats.map((r) => (
            <div key={r.seat} className={r.seat === youSeat ? '' : 'su-muted'}>
              {r.seat === youSeat ? 'You' : state.seats[r.seat].displayName}: took {r.pointsTaken} →{' '}
              <span className={r.delta > 0 ? 'su-outcome-Lose' : 'su-outcome-Win'}>+{r.delta}</span>
            </div>
          ))}
          <p className="su-muted">Next hand starting…</p>
        </div>
      )}

      {mySeat?.hand && (
        <div className="su-sp-hand">
          <div className="su-area-label">Your hand</div>
          <div className="su-card-row">
            {mySeat.hand.map((code) => {
              const isSelected = selected.includes(code);
              const canPlay = state.phase === 'Playing' && myTurn && (mySeat.legalCards?.includes(code) ?? false);
              const interactive = passing || canPlay;
              return (
                <button
                  key={code}
                  className={`su-sp-handcard${interactive ? ' su-sp-legal' : ''}${isSelected ? ' su-sp-selected' : ''}`}
                  disabled={!interactive}
                  onClick={() => (passing ? toggle(code) : playCard(code))}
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

function directionText(dir: string): string {
  switch (dir) {
    case 'Left': return 'to your left';
    case 'Right': return 'to your right';
    case 'Across': return 'across';
    default: return '';
  }
}

function statusLine(state: HeartsState, myTurn: boolean): string {
  switch (state.phase) {
    case 'WaitingForPlayers': return 'Waiting for players';
    case 'Passing': return `Passing ${directionText(state.passDirection)}`;
    case 'Playing':
      return `${myTurn ? 'Your turn' : 'Playing'} · trick ${state.trickNumber + 1}/13${state.heartsBroken ? ' · hearts broken' : ''}`;
    case 'HandComplete': return 'Hand complete';
    case 'GameOver': return 'Game over';
    default: return '';
  }
}

function SeatCard({ seat, isYou, isTurn, passing }: { seat: HeartsSeat; isYou: boolean; isTurn: boolean; passing: boolean }) {
  if (!seat.occupied) {
    return <div className="su-seat su-seat-empty"><div className="su-seat-name">Empty</div></div>;
  }
  return (
    <div className={`su-seat${isTurn ? ' su-seat-active' : ''}`}>
      <div className={`su-seat-name${isYou ? ' su-seat-you' : ''}`}>
        {isYou ? 'You' : seat.displayName}{seat.isBot ? ' (CPU)' : ''}
      </div>
      <div className="su-hand-meta">score {seat.score}</div>
      <div className="su-hand-meta">this hand +{seat.handPoints}</div>
      {passing && <div className="su-hand-meta su-muted">{seat.hasPassed ? 'passed' : 'choosing…'}</div>}
    </div>
  );
}
