import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ppApi, type Item } from '../api';

export function ItemSearchPage() {
  const [q, setQ] = useState('');
  const [items, setItems] = useState<Item[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const t = setTimeout(() => {
      setLoading(true);
      setError(null);
      ppApi.searchItems(q)
        .then(setItems)
        .catch((err) => setError(err?.message ?? 'Search failed'))
        .finally(() => setLoading(false));
    }, 250);
    return () => clearTimeout(t);
  }, [q]);

  return (
    <div>
      <h2>Item search</h2>
      <input
        className="pp-input"
        placeholder="Search items by name, brand, barcode…"
        value={q}
        onChange={(e) => setQ(e.target.value)}
      />
      {loading && <p className="pp-muted">Searching…</p>}
      {error && <p className="pp-error">{error}</p>}
      <ul style={{ listStyle: 'none', padding: 0, marginTop: 12 }}>
        {items.map((it) => (
          <li key={it.id} className="pp-card">
            <Link to={`items/${it.slug}`}>
              <strong>{it.canonicalName}</strong>
              {it.brand && <span className="pp-muted"> — {it.brand}</span>}
            </Link>
          </li>
        ))}
      </ul>
    </div>
  );
}
