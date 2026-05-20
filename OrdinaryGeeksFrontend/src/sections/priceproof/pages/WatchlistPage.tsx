import { useEffect, useState } from 'react';
import { ppApi, type Watchlist } from '../api';

export function WatchlistPage() {
  const [items, setItems] = useState<Watchlist[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    ppApi.listWatchlist().then(setItems).catch((e) => setError(e?.message ?? 'Load failed'));
  }, []);

  async function remove(id: number) {
    try {
      await ppApi.removeFromWatchlist(id);
      setItems((prev) => prev.filter((x) => x.id !== id));
    } catch (e: any) {
      setError(e?.message ?? 'Remove failed');
    }
  }

  return (
    <div>
      <h2>My watchlist</h2>
      {error && <p className="pp-error">{error}</p>}
      {items.length === 0 && <p className="pp-muted">Nothing in your watchlist yet.</p>}
      {items.map((w) => (
        <div key={w.id} className="pp-card pp-row" style={{ justifyContent: 'space-between' }}>
          <div>
            <strong>{w.itemName}</strong>
            {w.thresholdPct != null && <div className="pp-muted">Alert at -{w.thresholdPct}%</div>}
          </div>
          <button className="pp-button secondary" onClick={() => remove(w.id)}>Remove</button>
        </div>
      ))}
    </div>
  );
}
