import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { ppApi, type Item } from '../api';

export function SubmitPricePage() {
  const { slug } = useParams<{ slug: string }>();
  const nav = useNavigate();
  const [item, setItem] = useState<Item | null>(null);
  const [price, setPrice] = useState('');
  const [retailerId, setRetailerId] = useState('1');
  const [photo, setPhoto] = useState<File | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (slug) ppApi.getItem(slug).then(setItem).catch((e) => setError(e?.message ?? 'Load failed'));
  }, [slug]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!item) return;
    setBusy(true);
    setError(null);
    try {
      const fd = new FormData();
      fd.append('price', price);
      fd.append('retailerId', retailerId);
      if (photo) fd.append('photo', photo);
      await ppApi.submitPrice(item.id, fd);
      nav(`../items/${item.slug}`);
    } catch (err: any) {
      setError(err?.response?.data?.message ?? err?.message ?? 'Submit failed');
    } finally {
      setBusy(false);
    }
  }

  if (!item) return <p className="pp-muted">Loading…</p>;

  return (
    <div>
      <h2>Submit a price — {item.canonicalName}</h2>
      <form onSubmit={submit}>
        <div style={{ marginBottom: 12 }}>
          <label>Price (USD)<br />
            <input className="pp-input" type="number" step="0.01" required value={price} onChange={(e) => setPrice(e.target.value)} />
          </label>
        </div>
        <div style={{ marginBottom: 12 }}>
          <label>Retailer id<br />
            <input className="pp-input" type="number" required value={retailerId} onChange={(e) => setRetailerId(e.target.value)} />
          </label>
        </div>
        <div style={{ marginBottom: 12 }}>
          <label>Receipt photo (optional)<br />
            <input type="file" accept="image/*" onChange={(e) => setPhoto(e.target.files?.[0] ?? null)} />
          </label>
        </div>
        {error && <p className="pp-error">{error}</p>}
        <button type="submit" className="pp-button" disabled={busy}>
          {busy ? 'Submitting…' : 'Submit'}
        </button>
      </form>
    </div>
  );
}
