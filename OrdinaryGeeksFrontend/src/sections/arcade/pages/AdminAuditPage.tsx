import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { adminApi } from '@arcade/api/endpoints';

const PAGE_SIZE = 50;

/**
 * Read-only view of recent admin actions (promote, demote). Filters by
 * target player id if provided via query string.
 *
 * <p>Display names are snapshotted server-side at action time, so even
 * deleted/renamed players still show readable.</p>
 */
export function AdminAuditPage() {
  const [page, setPage] = useState(0);
  const targetId = new URLSearchParams(window.location.search).get('targetId') ?? undefined;

  const audit = useQuery({
    queryKey: ['admin', 'audit', targetId, page],
    queryFn: () => adminApi.audit({
      targetId,
      take: PAGE_SIZE,
      skip: page * PAGE_SIZE,
    }),
    placeholderData: (previous) => previous,
  });

  const rows = audit.data?.items ?? [];
  const total = audit.data?.total ?? 0;
  const totalPages = total > 0 ? Math.ceil(total / PAGE_SIZE) : 1;
  const hasNextPage = (page + 1) < totalPages;

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <h2 style={{ margin: 0 }}>Audit log</h2>
        <div className="spacer" />
        <Link to="/admin/players" className="muted" style={{ fontSize: 13 }}>
          ← Back to players
        </Link>
      </div>

      {targetId && (
        <div className="card muted" style={{ fontSize: 13 }}>
          Filtering to actions on <code>{targetId}</code>.{' '}
          <Link to="/admin/audit">Clear filter</Link>
        </div>
      )}

      {audit.isLoading && <div className="muted">Loading audit log…</div>}
      {audit.error && (
        <div className="error-text">Failed to load audit log: {(audit.error as Error).message}</div>
      )}

      {audit.data && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>When</th>
                <th>Action</th>
                <th>Actor</th>
                <th>Target</th>
              </tr>
            </thead>
            <tbody>
              {rows.length === 0 && (
                <tr>
                  <td colSpan={4} className="muted" style={{ textAlign: 'center', padding: 16 }}>
                    No audit entries yet.
                  </td>
                </tr>
              )}
              {rows.map((row) => (
                <tr key={row.id}>
                  <td className="muted" style={{ fontSize: 12 }}>
                    {new Date(row.at).toLocaleString()}
                  </td>
                  <td>
                    <span style={{
                      fontSize: 11,
                      fontWeight: 600,
                      color: row.action === 'promoted' ? 'var(--color-accent)' : 'var(--color-warning)',
                    }}>
                      {row.action.toUpperCase()}
                    </span>
                  </td>
                  <td>{row.actorDisplayName}</td>
                  <td>
                    {row.targetDisplayName}
                    <Link
                      to={`/admin/audit?targetId=${encodeURIComponent(row.targetId)}`}
                      className="muted"
                      style={{ marginLeft: 8, fontSize: 11 }}
                      title="Show only entries for this target"
                    >
                      filter
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <div className="row" style={{ alignItems: 'center' }}>
        <button
          disabled={page === 0 || audit.isFetching}
          onClick={() => setPage((p) => Math.max(0, p - 1))}
        >
          ← Previous
        </button>
        <span className="muted" style={{ fontSize: 12 }}>
          Page {page + 1} of {totalPages}
          {total > 0 && ` · ${total} total`}
        </span>
        <button
          disabled={
            audit.isFetching ||
            !audit.data ||
            !hasNextPage
          }
          onClick={() => setPage((p) => p + 1)}
        >
          Next →
        </button>
      </div>
    </div>
  );
}
