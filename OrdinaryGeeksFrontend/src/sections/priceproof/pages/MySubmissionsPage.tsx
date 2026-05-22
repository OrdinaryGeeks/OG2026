import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '@/api/client';

interface MyPriceEntry {
  priceEntryId: number;
  itemId: number;
  itemName: string;
  itemSlug: string;
  price: number;
  currency: string;
  originalPrice?: number | null;
  isAdvertisedSale: boolean;
  saleLabel?: string | null;
  observedAt: string;
  photoUrl?: string | null;
  photoIsPublic: boolean;
  status: number;
}

export function MySubmissionsPage() {
  const [rows, setRows] = useState<MyPriceEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    api
      .get<MyPriceEntry[]>('/api/priceproof/me/submissions')
      .then((r) => { if (!cancelled) setRows(r.data); })
      .catch((e) => { if (!cancelled) setError(e.message); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, []);

  if (loading) return <p>Loading…</p>;
  if (error) return <p style={{ color: 'crimson' }}>Error: {error}</p>;
  if (rows.length === 0) {
    return <p>You have not submitted any prices yet. Use the PriceProof app on your phone to submit one.</p>;
  }

  return (
    <div className="pp-my-submissions">
      <h2>My Submissions</h2>
      <table className="pp-table">
        <thead>
          <tr>
            <th>Item</th>
            <th>Price</th>
            <th>When</th>
            <th>Photo</th>
            <th>Status</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((r) => (
            <tr key={r.priceEntryId}>
              <td>
                <Link to={`items/${r.itemSlug}`}>{r.itemName}</Link>
              </td>
              <td>
                {r.currency} {r.price.toFixed(2)}
                {r.isAdvertisedSale && <span title="Advertised sale" style={{ marginLeft: 6 }}>🏷</span>}
              </td>
              <td>{new Date(r.observedAt).toLocaleDateString()}</td>
              <td>
                {r.photoUrl ? (
                  <a href={r.photoUrl} target="_blank" rel="noopener noreferrer">
                    <img src={r.photoUrl} alt="" style={{ height: 48, width: 48, objectFit: 'cover', borderRadius: 4 }} />
                  </a>
                ) : (
                  <span style={{ opacity: 0.5 }}>—</span>
                )}
              </td>
              <td>{statusLabel(r.status)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function statusLabel(s: number): string {
  // Mirrors OrdinaryGeeks.PriceProof.Domain.PriceEntryStatus byte values.
  switch (s) {
    case 0: return 'Pending';
    case 1: return 'Active';
    case 2: return 'Hidden';
    case 3: return 'Removed';
    default: return `Status ${s}`;
  }
}
