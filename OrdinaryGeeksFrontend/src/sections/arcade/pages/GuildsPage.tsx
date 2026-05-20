import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { guildsApi } from '@arcade/api/endpoints';
import type { GuildCreateRequest } from '@arcade/types/api';

/**
 * Guilds list + search + create. Detail/manage is on a separate page.
 *
 * <p>The /guilds list endpoint is AllowAnonymous so an unauthenticated
 * caller still sees the directory; we render it the same way regardless
 * of session because the Arcade shell already ensures a logged-in user.</p>
 */
export function GuildsPage() {
  const qc = useQueryClient();
  const [q, setQ] = useState('');
  const [creating, setCreating] = useState(false);

  const guilds = useQuery({
    queryKey: ['arcade', 'guilds', q],
    queryFn: () => guildsApi.list(q.trim() || undefined),
    placeholderData: (previous) => previous,
  });

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row" style={{ alignItems: 'center' }}>
        <h2 style={{ margin: 0 }}>Guilds</h2>
        <div className="spacer" />
        <button className="primary" onClick={() => setCreating(true)}>
          New guild
        </button>
      </div>

      <div className="row" style={{ gap: 8 }}>
        <input
          type="text"
          placeholder="Search by name…"
          value={q}
          onChange={(e) => setQ(e.target.value)}
          style={{ flexGrow: 1 }}
        />
      </div>

      {guilds.isLoading && <div className="muted">Loading guilds…</div>}
      {guilds.error && (
        <div className="error-text">
          {(guilds.error as Error).message}
        </div>
      )}

      {guilds.data && guilds.data.length === 0 && (
        <div className="card muted">
          {q.trim() ? `No guilds match "${q.trim()}".` : 'No guilds yet — be the first.'}
        </div>
      )}

      {guilds.data && guilds.data.length > 0 && (
        <div className="card" style={{ padding: 0 }}>
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Tag</th>
                <th>Members</th>
                <th>Created</th>
              </tr>
            </thead>
            <tbody>
              {guilds.data.map((g) => (
                <tr key={g.id}>
                  <td>
                    <Link to={`/arcade/guilds/${g.id}`}>{g.name}</Link>
                  </td>
                  <td className="muted">{g.tag ?? '—'}</td>
                  <td className="muted">{g.memberCount}</td>
                  <td className="muted">{new Date(g.createdAt).toLocaleDateString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {creating && (
        <CreateGuildDialog
          onClose={() => setCreating(false)}
          onCreated={() => {
            void qc.invalidateQueries({ queryKey: ['arcade', 'guilds'] });
            setCreating(false);
          }}
        />
      )}
    </div>
  );
}

function CreateGuildDialog({ onClose, onCreated }: {
  onClose: () => void;
  onCreated: () => void;
}) {
  const [name, setName] = useState('');
  const [tag, setTag] = useState('');
  const [description, setDescription] = useState('');
  const [error, setError] = useState<string | null>(null);

  const mutation = useMutation({
    mutationFn: (body: GuildCreateRequest) => guildsApi.create(body),
    onSuccess: onCreated,
    onError: (e: Error) => setError(e.message),
  });

  function submit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    if (!name.trim()) { setError('Name is required.'); return; }
    mutation.mutate({
      name: name.trim(),
      tag: tag.trim() || null,
      description: description.trim() || null,
    });
  }

  return (
    <div className="modal-backdrop" onClick={onClose} style={{
      position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.5)',
      display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 100,
    }}>
      <form
        className="card col"
        onClick={(e) => e.stopPropagation()}
        onSubmit={submit}
        style={{ gap: 12, minWidth: 360 }}
      >
        <h3 style={{ margin: 0 }}>Create guild</h3>

        {error && <div className="error-text">{error}</div>}

        <label className="col" style={{ gap: 4 }}>
          <span>Name</span>
          <input
            type="text"
            value={name}
            onChange={(e) => setName(e.target.value)}
            minLength={3}
            maxLength={64}
            autoFocus
            required
          />
        </label>
        <label className="col" style={{ gap: 4 }}>
          <span>Tag <span className="muted">(optional, ≤8 chars)</span></span>
          <input
            type="text"
            value={tag}
            onChange={(e) => setTag(e.target.value)}
            maxLength={8}
          />
        </label>
        <label className="col" style={{ gap: 4 }}>
          <span>Description <span className="muted">(optional)</span></span>
          <textarea
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            maxLength={1024}
            rows={3}
          />
        </label>

        <div className="row" style={{ gap: 8, justifyContent: 'flex-end' }}>
          <button type="button" onClick={onClose} disabled={mutation.isPending}>
            Cancel
          </button>
          <button type="submit" className="primary" disabled={mutation.isPending}>
            {mutation.isPending ? 'Creating…' : 'Create'}
          </button>
        </div>
      </form>
    </div>
  );
}
