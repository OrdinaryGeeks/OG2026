import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ppApi, type Item, type PriceEntry } from '../api';

export function ItemDetailPage() {
  const { slug } = useParams<{ slug: string }>();
  const [item, setItem] = useState<Item | null>(null);
  const [prices, setPrices] = useState<PriceEntry[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!slug) return;
    let cancelled = false;
    ppApi.getItem(slug)
      .then(async (it) => {
        if (cancelled) return;
        setItem(it);
        const bundle = await ppApi.getItemBundle(it.id).catch(() => null);
        if (cancelled || !bundle) return;
        setPrices(bundle.prices ?? []);
      })
      .catch((err) => setError(err?.message ?? 'Load failed'));
    return () => { cancelled = true; };
  }, [slug]);

  if (error) return <p className="pp-error">{error}</p>;
  if (!item) return <p className="pp-muted">Loading…</p>;

  return (
    <div>
      <Link to="..">← back</Link>
      <h2>{item.canonicalName}</h2>
      {item.brand && <p className="pp-muted">{item.brand}</p>}
      <Link to={`submit`} className="pp-button">Submit a price</Link>

      <h3 style={{ marginTop: 24 }}>Price history</h3>
      {prices.length === 0 && <p className="pp-muted">No prices recorded yet.</p>}
      {prices.map((p) => (
        <div key={p.id} className="pp-card pp-row">
          <strong>{p.currency} {p.price.toFixed(2)}</strong>
          <span className="pp-muted">{new Date(p.observedAt).toLocaleDateString()}</span>
        </div>
      ))}
    </div>
  );
}
