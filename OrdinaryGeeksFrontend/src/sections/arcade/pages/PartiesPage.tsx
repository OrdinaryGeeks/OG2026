import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { partiesApi } from '@arcade/api/endpoints';
import { useAuthStore } from '@arcade/auth/store';
import type { PartyDetail, PartySummary } from '@arcade/types/api';

/**
 * Parties (PartyGroups) — short-lived, transient. Each row in the list is
 * one party the caller belongs to; clicking it expands an inline detail
 * panel with the members and the owner-only actions.
 *
 * <p>Inviting works by GUID for now (matching what the backend expects).
 * A "by display name" search would need a `GET /players/search` endpoint
 * that doesn't exist yet — listed as a follow-up below.</p>
 */
export function PartiesPage() {
  const myPlayerId = useAuthStore((s) => s.user?.playerId);
  const qc = useQueryClient();

  const [createName, setCreateName] = useState('');
  const [expandedId, setExpandedId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const parties = useQuery({
    queryKey: ['arcade', 'parties'],
    queryFn: () => partiesApi.list(),
  });

  const createMutation = useMutation({
    mutationFn: (name: string | null) => partiesApi.create(name),
    onSuccess: (created) => {
      setCreateName('');
      setError(null);
      setExpandedId(created.id);
      void qc.invalidateQueries({ queryKey: ['arcade', 'parties'] });
    },
    onError: (e: Error) => setError(e.message),
  });

  function onCreate(e: React.FormEvent) {
    e.preventDefault();
    const trimmed = createName.trim();
    createMutation.mutate(trimmed.length === 0 ? null : trimmed);
  }

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <h2 style={{ margin: 0 }}>Parties</h2>
        <div className="spacer" />
      </div>

      {error && <div className="error-text">{error}</div>}

      <form onSubmit={onCreate} className="card col" style={{ gap: 8 }}>
        <label className="row" style={{ gap: 8, alignItems: 'center' }}>
          <span style={{ minWidth: 80 }}>Party name</span>
          <input
            type="text"
            value={createName}
            onChange={(e) => setCreateName(e.target.value)}
            placeholder="(optional — leave blank for unnamed)"
            style={{ flexGrow: 1 }}
            maxLength={120}
          />
        </label>
        <div className="row">
          <div className="spacer" />
          <button
            type="submit"
            className="primary"
            disabled={createMutation.isPending}
          >
            {createMutation.isPending ? 'Creating…' : 'Create party'}
          </button>
        </div>
      </form>

      {parties.isLoading && <div className="muted">Loading parties…</div>}
      {parties.error && (
        <div className="error-text">
          Failed to load parties: {(parties.error as Error).message}
        </div>
      )}

      {parties.data && parties.data.length === 0 && (
        <div className="card muted">
          You aren't in any parties. Create one above, or have someone invite you.
        </div>
      )}

      {parties.data && parties.data.length > 0 && (
        <div className="col" style={{ gap: 8 }}>
          {parties.data.map((p) => (
            <PartyRow
              key={p.id}
              party={p}
              myPlayerId={myPlayerId}
              expanded={expandedId === p.id}
              onToggle={() => setExpandedId(expandedId === p.id ? null : p.id)}
            />
          ))}
        </div>
      )}
    </div>
  );
}

function PartyRow({ party, myPlayerId, expanded, onToggle }: {
  party: PartySummary;
  myPlayerId: string | undefined;
  expanded: boolean;
  onToggle: () => void;
}) {
  const qc = useQueryClient();
  const iAmOwner = myPlayerId === party.ownerId;

  const detail = useQuery<PartyDetail>({
    queryKey: ['arcade', 'parties', party.id],
    queryFn: () => partiesApi.get(party.id),
    enabled: expanded,
  });

  const inviteMutation = useMutation({
    mutationFn: (playerId: string) => partiesApi.invite(party.id, playerId),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['arcade', 'parties', party.id] });
    },
  });

  const leaveMutation = useMutation({
    mutationFn: () => partiesApi.leave(party.id),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['arcade', 'parties'] });
    },
  });

  const disbandMutation = useMutation({
    mutationFn: () => partiesApi.disband(party.id),
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['arcade', 'parties'] });
    },
  });

  const [inviteId, setInviteId] = useState('');

  function onInvite(e: React.FormEvent) {
    e.preventDefault();
    const v = inviteId.trim();
    if (!v) return;
    inviteMutation.mutate(v, { onSuccess: () => setInviteId('') });
  }

  return (
    <div className="card col" style={{ gap: 8 }}>
      <div className="row" style={{ alignItems: 'center' }}>
        <button
          type="button"
          className="ghost"
          onClick={onToggle}
          aria-expanded={expanded}
        >
          {expanded ? '▾' : '▸'} {party.name ?? <em>(unnamed)</em>}
        </button>
        <div className="spacer" />
        <span className="muted">
          {iAmOwner ? 'You own this' : 'Member'}
          {' · '}
          joined {new Date(party.joinedAt).toLocaleDateString()}
        </span>
      </div>

      {expanded && (
        <div className="col" style={{ gap: 8, paddingLeft: 16 }}>
          {detail.isLoading && <div className="muted">Loading members…</div>}
          {detail.error && (
            <div className="error-text">
              {(detail.error as Error).message}
            </div>
          )}
          {detail.data && (
            <>
              <div className="col" style={{ gap: 4 }}>
                <strong>Members ({detail.data.members.length})</strong>
                <ul style={{ margin: 0, paddingLeft: 20 }}>
                  {detail.data.members.map((m) => (
                    <li key={m.id}>
                      {m.displayName}
                      {m.id === detail.data!.ownerId && (
                        <span className="muted"> · owner</span>
                      )}
                      {m.id === myPlayerId && (
                        <span className="muted"> · you</span>
                      )}
                    </li>
                  ))}
                </ul>
              </div>

              {iAmOwner && (
                <form onSubmit={onInvite} className="row" style={{ gap: 8 }}>
                  <input
                    type="text"
                    placeholder="Player GUID to invite"
                    value={inviteId}
                    onChange={(e) => setInviteId(e.target.value)}
                    style={{ flexGrow: 1, fontFamily: 'monospace' }}
                  />
                  <button
                    type="submit"
                    disabled={inviteMutation.isPending || !inviteId.trim()}
                  >
                    {inviteMutation.isPending ? 'Inviting…' : 'Invite'}
                  </button>
                </form>
              )}
              {iAmOwner && inviteMutation.error && (
                <div className="error-text">
                  {(inviteMutation.error as Error).message}
                </div>
              )}

              <div className="row" style={{ gap: 8 }}>
                <div className="spacer" />
                {!iAmOwner && (
                  <button
                    type="button"
                    onClick={() => leaveMutation.mutate()}
                    disabled={leaveMutation.isPending}
                  >
                    {leaveMutation.isPending ? 'Leaving…' : 'Leave party'}
                  </button>
                )}
                {iAmOwner && (
                  <button
                    type="button"
                    className="danger"
                    onClick={() => {
                      if (confirm('Disband this party? Every member is removed.'))
                        disbandMutation.mutate();
                    }}
                    disabled={disbandMutation.isPending}
                  >
                    {disbandMutation.isPending ? 'Disbanding…' : 'Disband'}
                  </button>
                )}
              </div>
            </>
          )}
        </div>
      )}
    </div>
  );
}
