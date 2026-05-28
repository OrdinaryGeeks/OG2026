const SUIT_SYMBOL: Record<string, string> = { C: '♣', D: '♦', H: '♥', S: '♠' };

/** Renders one card from its wire code (e.g. "AS", "10H", "KC"); "??" is the
 *  face-down dealer hole card. */
export function CardView({ code }: { code: string }) {
  if (code === '??') {
    return <div className="su-card su-card-back" aria-label="Face-down card" />;
  }
  const suit = code.slice(-1);
  const rank = code.slice(0, -1);
  const red = suit === 'D' || suit === 'H';
  return (
    <div className={`su-card${red ? ' su-card-red' : ''}`}>
      <span className="su-card-rank">{rank}</span>
      <span className="su-card-suit">{SUIT_SYMBOL[suit] ?? suit}</span>
    </div>
  );
}

export function CardRow({ cards }: { cards: string[] }) {
  return (
    <div className="su-card-row">
      {cards.map((c, i) => <CardView key={`${c}-${i}`} code={c} />)}
    </div>
  );
}
