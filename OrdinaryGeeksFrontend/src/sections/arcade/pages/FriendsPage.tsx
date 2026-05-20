import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { friendsApi } from '@arcade/api/endpoints';
import type { FriendRow } from '@arcade/types/api';

/**
 * Friends manager — sectioned into Accepted / Incoming requests /
 * Pending (outgoing) / Blocked. Each section runs the appropriate set
 * of actions (accept/decline/remove/etc.) so the UI doesn't have to
 * conditional inside a single big row.
 */
export function FriendsPage() {
  const qc = useQueryClient();
  const [requestId, setRequestId] = useState('');
  const [error, setError] = useState<string | null>(null);

  const friends = useQuery({
    queryKey: ['arcade', 'friends'],
    queryFn: () => friendsApi.list(),
  });

  const sections = useMemo(() => groupByStatus(friends.data ?? []), [friends.data]);

  function invalidate() {
    void qc.invalidateQueries({ queryKey: ['arcade', 'friends'] });
  }

  const requestMutation = useMutation({
    mutationFn: (playerId: string) => friendsApi.request(playerId),
    onSuccess: () => {
      setRequestId('');
      setError(null);
      invalidate();
    },
    onError: (e: Error) => setError(e.message),
  });

  function onRequest(e: React.FormEvent) {
    e.preventDefault();
    const v = requestId.trim();
    if (!v) return;
    requestMutation.mutate(v);
  }

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <h2 style={{ margin: 0 }}>Friends</h2>
        <div className="spacer" />
      </div>

      {error && <div className="error-text">{error}</div>}

      <form onSubmit={onRequest} className="card col" style={{ gap: 8 }}>
        <label className="row" style={{ gap: 8, alignItems: 'center' }}>
          <span style={{ minWidth: 80 }}>Player GUID</span>
          <input
            type="text"
            value={requestId}
            onChange={(e) => setRequestId(e.target.value)}
            placeholder="Paste a player id to send a friend request"
            style={{ flexGrow: 1, fontFamily: 'monospace' }}
          />
        </label>
        <div className="row">
          <div className="muted" style={{ fontSize: 12 }}>
            Send a friend request by player GUID. A "search by display name"
            endpoint isn't shipped yet — for now copy the id from another tab.
          </div>
          <div className="spacer" />
          <button
            type="submit"
            className="primary"
            disabled={requestMutation.isPending || !requestId.trim()}
          >
            {requestMutation.isPending ? 'Sending…' : 'Send request'}
          </button>
        </div>
      </form>

      {friends.isLoading && <div className="muted">Loading friends…</div>}
      {friends.error && (
        <div className="error-text">
          Failed to load friends: {(friends.error as Error).message}
        </div>
      )}

      {friends.data && (
        <>
          <Section
            title="Incoming requests"
            empty="No incoming friend requests."
            rows={sections.incoming}
            renderActions={(row) => (
              <>
                <button
                  onClick={() => friendsApi.accept(row.playerId).then(invalidate)}
                  className="primary"
                >
                  Accept
                </button>
                <button onClick={() => friendsApi.decline(row.playerId).then(invalidate)}>
                  Decline
                </button>
                <button
                  className="danger"
                  onClick={() => friendsApi.block(row.playerId).then(invalidate)}
                >
                  Block
                </button>
              </>
            )}
          />

          <Section
            title="Accepted"
            empty="No friends yet."
            rows={sections.accepted}
            renderActions={(row) => (
              <>
                <button
                  onClick={() => {
                    if (confirm(`Remove ${row.displayName} from your friends?`))
                      friendsApi.remove(row.playerId).then(invalidate);
                  }}
                >
                  Unfriend
                </button>
                <button
                  className="danger"
                  onClick={() => friendsApi.block(row.playerId).then(invalidate)}
                >
                  Block
                </button>
              </>
            )}
          />

          <Section
            title="Sent (pending)"
            empty="No outgoing requests."
            rows={sections.pending}
            renderActions={(row) => (
              <button
                onClick={() => friendsApi.remove(row.playerId).then(invalidate)}
              >
                Cancel request
              </button>
            )}
          />

          <Section
            title="Blocked by me"
            empty="Nobody blocked."
            rows={sections.blockedByMe}
            renderActions={(row) => (
              <button
                onClick={() => friendsApi.remove(row.playerId).then(invalidate)}
              >
                Unblock
              </button>
            )}
          />

          {sections.blockedByThem.length > 0 && (
            <Section
              title="They blocked you"
              empty=""
              rows={sections.blockedByThem}
              renderActions={() => (
                <span className="muted">No action available.</span>
              )}
            />
          )}
        </>
      )}
    </div>
  );
}

function Section({ title, empty, rows, renderActions }: {
  title: string;
  empty: string;
  rows: FriendRow[];
  renderActions: (row: FriendRow) => React.ReactNode;
}) {
  return (
    <div className="col" style={{ gap: 8 }}>
      <h3 style={{ margin: 0 }}>{title}</h3>
      {rows.length === 0 ? (
        <div className="card muted">{empty}</div>
      ) : (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>Player</th>
                <th>Since</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {rows.map((r) => (
                <tr key={r.playerId}>
                  <td>
                    {r.displayName}
                    <div className="muted" style={{ fontSize: 11, fontFamily: 'monospace' }}>
                      {r.playerId}
                    </div>
                  </td>
                  <td className="muted">{new Date(r.updatedAt).toLocaleDateString()}</td>
                  <td>
                    <div className="row" style={{ gap: 4, justifyContent: 'flex-end' }}>
                      {renderActions(r)}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

function groupByStatus(rows: FriendRow[]) {
  const out = {
    accepted: [] as FriendRow[],
    incoming: [] as FriendRow[],
    pending: [] as FriendRow[],
    blockedByMe: [] as FriendRow[],
    blockedByThem: [] as FriendRow[],
  };
  for (const r of rows) {
    switch (r.status) {
      case 'accepted': out.accepted.push(r); break;
      case 'pending-incoming': out.incoming.push(r); break;
      case 'pending-outgoing': out.pending.push(r); break;
      case 'blocked-by-me': out.blockedByMe.push(r); break;
      case 'blocked-by-them': out.blockedByThem.push(r); break;
    }
  }
  return out;
}
