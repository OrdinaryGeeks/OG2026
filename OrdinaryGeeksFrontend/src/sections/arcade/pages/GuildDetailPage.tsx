import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { guildsApi } from '@arcade/api/endpoints';
import { useAuthStore } from '@arcade/auth/store';
import type { GuildMember, GuildRole } from '@arcade/types/api';

/**
 * Guild detail page. Shows the guild's metadata and member roster, plus
 * the action set the caller's role allows:
 *
 *  - Not a member: Join button.
 *  - Member: Leave button.
 *  - Officer: Leave + kick non-officer members.
 *  - Leader: Leave (auto-transfers leadership), promote/demote/kick anyone
 *    except the leader themselves.
 */
export function GuildDetailPage() {
  const { id = '' } = useParams<{ id: string }>();
  const myPlayerId = useAuthStore((s) => s.user?.playerId);
  const nav = useNavigate();
  const qc = useQueryClient();

  const guild = useQuery({
    queryKey: ['arcade', 'guild', id],
    queryFn: () => guildsApi.get(id),
    enabled: !!id,
  });

  function invalidate() {
    void qc.invalidateQueries({ queryKey: ['arcade', 'guild', id] });
    void qc.invalidateQueries({ queryKey: ['arcade', 'guilds'] });
  }

  const joinMutation = useMutation({
    mutationFn: () => guildsApi.join(id),
    onSuccess: invalidate,
  });
  const leaveMutation = useMutation({
    mutationFn: () => guildsApi.leave(id),
    onSuccess: () => {
      invalidate();
      // If we were the only member, the guild auto-disbands and the detail
      // route 404s afterwards — kick the user back to the list.
      nav('/arcade/guilds');
    },
  });
  const promoteMutation = useMutation({
    mutationFn: (playerId: string) => guildsApi.promote(id, playerId),
    onSuccess: invalidate,
  });
  const demoteMutation = useMutation({
    mutationFn: (playerId: string) => guildsApi.demote(id, playerId),
    onSuccess: invalidate,
  });
  const kickMutation = useMutation({
    mutationFn: (playerId: string) => guildsApi.kick(id, playerId),
    onSuccess: invalidate,
  });

  if (guild.isLoading) return <div className="muted">Loading guild…</div>;
  if (guild.error) {
    return <div className="error-text">{(guild.error as Error).message}</div>;
  }
  if (!guild.data) return null;

  const g = guild.data;
  const myRow: GuildMember | undefined = g.members.find((m) => m.playerId === myPlayerId);
  const myRole: GuildRole | null = myRow?.role ?? null;
  const iAmLeader = myRole === 'leader';
  const iAmOfficer = myRole === 'officer';

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row" style={{ alignItems: 'baseline' }}>
        <Link to="/arcade/guilds" className="muted" style={{ textDecoration: 'none' }}>
          ← All guilds
        </Link>
        <div className="spacer" />
        {myRole == null && (
          <button
            className="primary"
            onClick={() => joinMutation.mutate()}
            disabled={joinMutation.isPending}
          >
            {joinMutation.isPending ? 'Joining…' : 'Join guild'}
          </button>
        )}
        {myRole != null && (
          <button
            onClick={() => {
              if (iAmLeader && g.members.length > 1) {
                if (!confirm('Leaving as leader will transfer leadership to the longest-serving officer (or member). Continue?'))
                  return;
              } else if (iAmLeader && g.members.length === 1) {
                if (!confirm('You are the only member. Leaving will disband the guild. Continue?'))
                  return;
              }
              leaveMutation.mutate();
            }}
            disabled={leaveMutation.isPending}
          >
            {leaveMutation.isPending ? 'Leaving…' : 'Leave'}
          </button>
        )}
      </div>

      <div className="card col" style={{ gap: 4 }}>
        <div className="row" style={{ alignItems: 'baseline', gap: 12 }}>
          <h2 style={{ margin: 0 }}>{g.name}</h2>
          {g.tag && <span className="muted">[{g.tag}]</span>}
          <div className="spacer" />
          <span className="muted">{g.members.length} member{g.members.length === 1 ? '' : 's'}</span>
        </div>
        {g.description && <div style={{ whiteSpace: 'pre-wrap' }}>{g.description}</div>}
        <div className="muted" style={{ fontSize: 12 }}>
          Founded {new Date(g.createdAt).toLocaleDateString()}
        </div>
      </div>

      <h3 style={{ margin: 0 }}>Members</h3>
      <div className="card" style={{ padding: 0 }}>
        <table>
          <thead>
            <tr>
              <th>Player</th>
              <th>Role</th>
              <th>Joined</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {g.members.map((m) => {
              const isMe = m.playerId === myPlayerId;
              const isTargetLeader = m.role === 'leader';
              const canPromote = iAmLeader && !isMe && m.role === 'member';
              const canDemote = iAmLeader && !isMe && m.role === 'officer';
              // Officer can kick members but not other officers / the leader.
              const canKick =
                !isMe && !isTargetLeader && (iAmLeader || (iAmOfficer && m.role === 'member'));

              return (
                <tr key={m.playerId}>
                  <td>
                    {m.displayName}
                    {isMe && <span className="muted"> · you</span>}
                  </td>
                  <td>
                    {m.role}
                    {isTargetLeader && <span className="muted"> 👑</span>}
                  </td>
                  <td className="muted">{new Date(m.joinedAt).toLocaleDateString()}</td>
                  <td>
                    <div className="row" style={{ gap: 4, justifyContent: 'flex-end' }}>
                      {canPromote && (
                        <button
                          onClick={() => promoteMutation.mutate(m.playerId)}
                          disabled={promoteMutation.isPending}
                        >
                          Promote
                        </button>
                      )}
                      {canDemote && (
                        <button
                          onClick={() => demoteMutation.mutate(m.playerId)}
                          disabled={demoteMutation.isPending}
                        >
                          Demote
                        </button>
                      )}
                      {canKick && (
                        <button
                          className="danger"
                          onClick={() => {
                            if (confirm(`Kick ${m.displayName} from ${g.name}?`))
                              kickMutation.mutate(m.playerId);
                          }}
                          disabled={kickMutation.isPending}
                        >
                          Kick
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}
