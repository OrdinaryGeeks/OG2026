import { useEffect, useState } from 'react';
import { useAuthStore } from '@/auth/authStore';
import { ppApi } from '../api';

export function ReportsPage() {
  const isModerator = useAuthStore((s) => s.user?.roles.includes('PriceProofModerator')) ?? false;
  const [reports, setReports] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!isModerator) return;
    ppApi.listReports().then(setReports).catch((e) => setError(e?.message ?? 'Load failed'));
  }, [isModerator]);

  if (!isModerator) {
    return (
      <div>
        <h2>Reports</h2>
        <p className="pp-muted">Only PriceProof moderators can view this page. You can report a suspicious price on any item's detail page.</p>
      </div>
    );
  }

  async function moderate(id: number, action: 'uphold' | 'dismiss') {
    try {
      await ppApi.moderateReport(id, action);
      setReports((prev) => prev.filter((r: any) => r.id !== id));
    } catch (e: any) {
      setError(e?.message ?? 'Action failed');
    }
  }

  return (
    <div>
      <h2>Reports queue</h2>
      {error && <p className="pp-error">{error}</p>}
      {reports.length === 0 && <p className="pp-muted">Queue empty.</p>}
      {reports.map((r: any) => (
        <div key={r.id} className="pp-card">
          <p><strong>{r.reason}</strong></p>
          <p className="pp-muted">Price {r.priceId} — reported by user {r.reporterId}</p>
          <div className="pp-row">
            <button className="pp-button" onClick={() => moderate(r.id, 'uphold')}>Uphold</button>
            <button className="pp-button secondary" onClick={() => moderate(r.id, 'dismiss')}>Dismiss</button>
          </div>
        </div>
      ))}
    </div>
  );
}
