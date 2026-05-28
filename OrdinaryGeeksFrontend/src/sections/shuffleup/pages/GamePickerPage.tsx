import { useNavigate } from 'react-router-dom';

export function GamePickerPage() {
  const navigate = useNavigate();
  return (
    <div className="su-wrap">
      <div className="su-header">
        <div className="su-title">ShuffleUp</div>
      </div>
      <p className="su-muted">Pick a game.</p>
      <div className="su-grid">
        <button className="su-game-card" onClick={() => navigate('/shuffleup/blackjack')}>
          <div className="su-game-emoji">21</div>
          <div className="su-game-name">Blackjack</div>
          <div className="su-muted">Beat the dealer. Solo vs computer or at a shared table.</div>
        </button>
        <button className="su-game-card" onClick={() => navigate('/shuffleup/spades')}>
          <div className="su-game-emoji">♠</div>
          <div className="su-game-name">Spades</div>
          <div className="su-muted">Partnership trick-taking to {250}. Bid, then take your tricks.</div>
        </button>
        <button className="su-game-card" onClick={() => navigate('/shuffleup/hearts')}>
          <div className="su-game-emoji" style={{ color: '#ff6b6b' }}>♥</div>
          <div className="su-game-name">Hearts</div>
          <div className="su-muted">Dodge hearts and the Queen of Spades. Lowest score wins.</div>
        </button>
        <button className="su-game-card" onClick={() => navigate('/shuffleup/ginrummy')}>
          <div className="su-game-emoji">🃏</div>
          <div className="su-game-name">Gin Rummy</div>
          <div className="su-muted">Two-player draw &amp; discard. Build runs and sets, then knock or go gin.</div>
        </button>
        <button className="su-game-card" onClick={() => navigate('/shuffleup/poker')}>
          <div className="su-game-emoji">♣</div>
          <div className="su-game-name">Poker</div>
          <div className="su-muted">Texas Hold'em or Five-Card Draw vs players or bots. Bet, bluff, take the pot.</div>
        </button>
      </div>
    </div>
  );
}
