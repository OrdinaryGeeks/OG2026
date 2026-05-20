import { useEffect, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { adminApi } from '@arcade/api/endpoints';
import { useAuthStore } from '@arcade/auth/store';
import type { AdminPlayerSummary } from '@arcade/types/api';
import { Link } from 'react-router-dom';

const PAGE_SIZE = 25;

/**
 * Admin page for managing other admins.
 *
 * <p>Layout: search bar + (optional) admin-only filter, then a table of
 * players. Each row has a Promote/Demote button depending on current
 * <code>isAdmin</code>. Confirmation modal protects against fat-fingering.</p>
 *
 * <p>The "demote the last admin" 409 is shown inline as a banner. Other
 * server errors surface the same way.</p>
 *
 * <p>Self-demotion is allowed by the backend (when another admin exists).
 * The UI surfaces a stronger confirmation message in that case so the user
 * understands they're stepping down — they'll lose access to this very page
 * after the action lands.</p>
 */
export function AdminPlayersPage() {
  const myPlayerId = useAuthStore((s) => s.user?.playerId);

  const [search, setSearch] = useState('');
  const [adminOnly, setAdminOnly] = useState(false);
  const [page, setPage] = useState(0);
  const [confirm, setConfirm] = useState<{
    target: AdminPlayerSummary;
    action: 'promote' | 'demote';
  } | null>(null);

  const qc = useQueryClient();

  const players = useQuery({
    // Include adminOnly in the key so toggling it triggers a refetch with the
    // new server-side filter rather than using the cached unfiltered list.
    queryKey: ['admin', 'players', search, adminOnly, page],
    queryFn: () => adminApi.listPlayers({
      search: search.trim() || undefined,
      adminOnly: adminOnly || undefined,
      take: PAGE_SIZE,
      skip: page * PAGE_SIZE,
    }),
    // Keep the previous page visible while the next one loads — avoids the
    // "table flashes empty" effect while typing in the search box.
    placeholderData: (previous) => previous,
  });

  // Server is the source of truth for filtering. The previous client-side
  // filter was correctness-broken: a page of 25 non-admins would render
  // "no admins on this page" even if pages 2+ contained admins. Pushing
  // adminOnly to the backend fixes that.
  const rows = players.data?.items ?? [];
  const total = players.data?.total ?? 0;
  const totalPages = total > 0 ? Math.ceil(total / PAGE_SIZE) : 1;
  const hasNextPage = (page + 1) < totalPages;

  const promoteMutation = useMutation({
    mutationFn: (playerId: string) => adminApi.promote(playerId),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['admin', 'players'] });
      void qc.invalidateQueries({ queryKey: ['admin', 'audit'] });
      setConfirm(null);
    },
  });

  const demoteMutation = useMutation({
    mutationFn: (playerId: string) => adminApi.demote(playerId),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['admin', 'players'] });
      void qc.invalidateQueries({ queryKey: ['admin', 'audit'] });
      setConfirm(null);
    },
  });

  const isMutating = promoteMutation.isPending || demoteMutation.isPending;
  const mutationError = (promoteMutation.error ?? demoteMutation.error) as Error | null;

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <h2 style={{ margin: 0 }}>Players</h2>
        <div className="spacer" />
        <Link to="/admin/audit" className="muted" style={{ fontSize: 13 }}>
          View audit log →
        </Link>
      </div>

      <div className="card">
        <div className="row" style={{ gap: 12, alignItems: 'center', flexWrap: 'wrap' }}>
          <input
            type="search"
            placeholder="Search by display name or email…"
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(0); }}
            style={{ flex: 1, minWidth: 240 }}
          />
          <label className="row" style={{ gap: 6, fontSize: 13, alignItems: 'center' }}>
            <input
              type="checkbox"
              checked={adminOnly}
              onChange={(e) => { setAdminOnly(e.target.checked); setPage(0); }}
            />
            Show admins only
          </label>
        </div>
      </div>

      {mutationError && (
        <div className="card" style={{ borderColor: 'var(--color-warning)', color: 'var(--color-warning)' }}>
          {mutationError.message}
        </div>
      )}

      {players.isLoading && <div className="muted">Loading players…</div>}
      {players.error && (
        <div className="error-text">Failed to load players: {(players.error as Error).message}</div>
      )}

      {players.data && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>Display name</th>
                <th>Email</th>
                <th>Created</th>
                <th>Admin?</th>
                <th style={{ width: 1 }}></th>
              </tr>
            </thead>
            <tbody>
              {rows.length === 0 && (
                <tr>
                  <td colSpan={5} className="muted" style={{ textAlign: 'center', padding: 16 }}>
                    {adminOnly ? 'No admins match this search.' : 'No players match this search.'}
                  </td>
                </tr>
              )}
              {rows.map((p) => {
                const isSelf = p.id === myPlayerId;
                return (
                  <tr key={p.id}>
                    <td>
                      {p.displayName}
                      {isSelf && <span className="muted" style={{ marginLeft: 6, fontSize: 11 }}>(you)</span>}
                    </td>
                    <td className="muted">{p.email ?? <span style={{ opacity: 0.5 }}>—</span>}</td>
                    <td className="muted" style={{ fontSize: 12 }}>
                      {new Date(p.createdAt).toLocaleDateString()}
                    </td>
                    <td>
                      {p.isAdmin ? (
                        <span style={{ color: 'var(--color-accent)', fontWeight: 600, fontSize: 12 }}>
                          ADMIN
                        </span>
                      ) : (
                        <span className="muted" style={{ fontSize: 12 }}>player</span>
                      )}
                    </td>
                    <td>
                      {p.isAdmin ? (
                        <button
                          disabled={isMutating}
                          onClick={() => setConfirm({ target: p, action: 'demote' })}
                        >
                          Demote
                        </button>
                      ) : (
                        <button
                          className="primary"
                          disabled={isMutating}
                          onClick={() => setConfirm({ target: p, action: 'promote' })}
                        >
                          Promote
                        </button>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {/* Pagination — Total comes from the server so we can render
          "page X of Y" instead of guessing whether more pages exist. */}
      <div className="row" style={{ alignItems: 'center' }}>
        <button
          disabled={page === 0 || players.isFetching}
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
            players.isFetching ||
            !players.data ||
            !hasNextPage
          }
          onClick={() => setPage((p) => p + 1)}
        >
          Next →
        </button>
      </div>

      {confirm && (
        <ConfirmationModal
          target={confirm.target}
          action={confirm.action}
          isSelf={confirm.target.id === myPlayerId}
          isPending={isMutating}
          onCancel={() => setConfirm(null)}
          onConfirm={() => {
            if (confirm.action === 'promote') promoteMutation.mutate(confirm.target.id);
            else demoteMutation.mutate(confirm.target.id);
          }}
        />
      )}
    </div>
  );
}

export interface ConfirmationProps {
  target: AdminPlayerSummary;
  action: 'promote' | 'demote';
  isSelf: boolean;
  isPending: boolean;
  onCancel: () => void;
  onConfirm: () => void;
}

export function ConfirmationModal({ target, action, isSelf, isPending, onCancel, onConfirm }: ConfirmationProps) {
  const verb = action === 'promote' ? 'Promote' : 'Demote';
  const cancelRef = useRef<HTMLButtonElement>(null);

  // Escape closes the modal as a cancel. The handler attaches to document
  // because focus might land on the backdrop or inside the dialog; either
  // way we want Esc to dismiss. Mirror the existing outside-click cancel.
  // Ignore Esc while a mutation is in-flight to avoid abandoning the request
  // (consistent with the Cancel button being `disabled={isPending}`).
  useEffect(() => {
    function onKeyDown(e: KeyboardEvent) {
      if (e.key === 'Escape' && !isPending) {
        e.preventDefault();
        onCancel();
      }
    }
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  }, [onCancel, isPending]);

  // Focus the Cancel button on mount. Safer default for both promote and
  // demote — a stray Enter never confirms a privilege change. The user
  // who opened this modal already clicked the row's action button; making
  // them re-tab to the destructive option is a deliberate friction.
  useEffect(() => {
    cancelRef.current?.focus();
  }, []);

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-labelledby="admin-confirm-title"
      onClick={onCancel}
      style={{
        position: 'fixed', inset: 0,
        background: 'rgba(0, 0, 0, 0.5)',
        display: 'flex', alignItems: 'center', justifyContent: 'center',
        zIndex: 100,
      }}
    >
      <div
        className="card"
        onClick={(e) => e.stopPropagation()}
        style={{ maxWidth: 480, background: 'var(--color-bg-elev-2)' }}
      >
        <h3 id="admin-confirm-title" style={{ marginTop: 0 }}>
          {verb} {target.displayName}?
        </h3>
        {action === 'promote' && (
          <p className="muted" style={{ fontSize: 13 }}>
            They'll gain full admin access — same permissions as you. They can
            edit games, manage data files, and promote or demote other players,
            including you.
          </p>
        )}
        {action === 'demote' && !isSelf && (
          <p className="muted" style={{ fontSize: 13 }}>
            They'll lose admin access. Their existing access tokens stop
            working for write endpoints immediately, and their refresh tokens
            are revoked — they'll need to log in again.
          </p>
        )}
        {action === 'demote' && isSelf && (
          <p style={{ fontSize: 13, color: 'var(--color-warning)' }}>
            <strong>You are demoting yourself.</strong> You will lose access to
            this admin page and will need another admin to restore your
            privileges. The system refuses to demote the last remaining admin,
            so this only works if at least one other admin exists.
          </p>
        )}
        <div className="row" style={{ marginTop: 16 }}>
          <div className="spacer" />
          <button ref={cancelRef} onClick={onCancel} disabled={isPending}>Cancel</button>
          <button
            className={action === 'promote' ? 'primary' : 'danger'}
            onClick={onConfirm}
            disabled={isPending}
          >
            {isPending ? `${verb}…` : `${verb} ${target.displayName}`}
          </button>
        </div>
      </div>
    </div>
  );
}
