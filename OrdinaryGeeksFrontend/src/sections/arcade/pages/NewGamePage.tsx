import { useEffect, useMemo, useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router-dom';
import { dataFilesApi, gamesApi, schemasApi } from '@arcade/api/endpoints';
import type { Envelope } from '@arcade/types/api';
import { ApiError } from '@arcade/api/client';
import { pickEditor } from '@arcade/editors/registry';
import { useAuthStore as useArcadeStore } from '@arcade/auth/store';
import { STARTER_PACKS, findStarterPack } from '@arcade/starters/packs';

interface ManifestData {
  gameId?: string;
  displayName?: string;
  description?: string;
  supportedModes?: string[];
  hasCampaign?: boolean;
  campaignSupportsMultiplayer?: boolean;
  minPlayers?: number;
  maxPlayers?: number;
  [key: string]: unknown;
}

interface SeedResult {
  kind: string;
  id: string;
  ok: boolean;
  message?: string;
}

const SLUG_RE = /^[a-z0-9](?:[a-z0-9-]{0,62}[a-z0-9])?$/;
const STARTER_NONE = 'empty';

export function NewGamePage() {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const isAdmin = useArcadeStore((s) => s.user?.isAdmin ?? false);

  const schemaQ = useQuery({
    queryKey: ['schema', 'GameManifest'],
    queryFn: () => schemasApi.kind('GameManifest'),
    staleTime: Infinity,
  });

  const [draft, setDraft] = useState<Envelope<ManifestData> | null>(null);
  const [starterId, setStarterId] = useState<string>(STARTER_NONE);
  const [errors, setErrors] = useState<Array<{ path: string; message: string }>>([]);
  const [phase, setPhase] = useState<'idle' | 'creating' | 'seeding'>('idle');
  const [seedResults, setSeedResults] = useState<SeedResult[]>([]);
  const [createdSlug, setCreatedSlug] = useState<string | null>(null);

  useEffect(() => {
    if (schemaQ.data && !draft) {
      setDraft({
        $schema: 'arcadeforge.v1',
        kind: 'GameManifest',
        id: '',
        version: 1,
        gameId: null,
        data: {
          gameId: '',
          displayName: '',
          supportedModes: ['single-player'],
          minPlayers: 1,
          maxPlayers: 1,
        },
      });
    }
  }, [schemaQ.data, draft]);

  const Editor = useMemo(() => pickEditor('GameManifest'), []);

  if (!isAdmin) {
    return (
      <div className="card error-text">
        Creating games requires an admin account.{' '}
        <Link to="/arcade/games">Back to games</Link>
      </div>
    );
  }

  if (schemaQ.isLoading) return <div className="muted">Loading schema…</div>;
  if (schemaQ.error) {
    return <div className="error-text">Failed to load schema: {(schemaQ.error as Error).message}</div>;
  }
  if (!draft || !schemaQ.data) return null;

  const slug = draft.data.gameId ?? '';
  const slugError =
    slug.length === 0
      ? 'Slug is required.'
      : !SLUG_RE.test(slug)
      ? 'Use lowercase letters, digits, and hyphens (max 64).'
      : null;
  const displayNameError =
    !draft.data.displayName || draft.data.displayName.trim() === ''
      ? 'Display name is required.'
      : null;

  const busy = phase !== 'idle';
  const failedSeeds = seedResults.filter((r) => !r.ok);

  const onCreate = async () => {
    setErrors([]);
    const localErrors: Array<{ path: string; message: string }> = [];
    if (slugError) localErrors.push({ path: 'data.gameId', message: slugError });
    if (displayNameError) localErrors.push({ path: 'data.displayName', message: displayNameError });
    if (localErrors.length) {
      setErrors(localErrors);
      return;
    }

    setPhase('creating');
    setSeedResults([]);

    try {
      // Backend derives slug from data.gameId. Envelope id mirrors it so the
      // record looks consistent in API responses.
      await gamesApi.create({ ...draft, id: slug });
      qc.invalidateQueries({ queryKey: ['games'] });
      setCreatedSlug(slug);
    } catch (err) {
      setPhase('idle');
      if (err instanceof ApiError) {
        setErrors(err.details ?? [{ path: '$', message: err.message }]);
      } else {
        setErrors([{ path: '$', message: (err as Error).message }]);
      }
      return;
    }

    const pack = findStarterPack(starterId);
    if (!pack) {
      navigate(`/games/${encodeURIComponent(slug)}`, { replace: true });
      return;
    }

    setPhase('seeding');
    const results: SeedResult[] = [];
    for (const env of pack.build(slug)) {
      try {
        await dataFilesApi.create(slug, env);
        results.push({ kind: env.kind, id: env.id, ok: true });
      } catch (err) {
        const msg =
          err instanceof ApiError
            ? `${err.message}${err.details ? ' — ' + err.details.map((d) => `${d.path}: ${d.message}`).join('; ') : ''}`
            : (err as Error).message;
        results.push({ kind: env.kind, id: env.id, ok: false, message: msg });
      }
      // Render mid-flight progress.
      setSeedResults([...results]);
    }
    qc.invalidateQueries({ queryKey: ['datafiles', slug] });

    if (results.every((r) => r.ok)) {
      navigate(`/games/${encodeURIComponent(slug)}`, { replace: true });
    } else {
      // Stay on the page so the author can review which seeds failed.
      // The game itself was created, so they can also click "Open game"
      // and re-run individual envelope creates from the data-file UI.
      setPhase('idle');
    }
  };

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <div className="col" style={{ gap: 2 }}>
          <div className="muted" style={{ fontSize: 12 }}>
            <Link to="/arcade/games">← Games</Link>
          </div>
          <h2 style={{ margin: 0 }}>New game</h2>
        </div>
        <div className="spacer" />
        {createdSlug && (
          <button onClick={() => navigate(`/games/${encodeURIComponent(createdSlug)}`)}>
            Open game
          </button>
        )}
        <button
          className="primary"
          onClick={onCreate}
          disabled={busy || !!createdSlug}
        >
          {phase === 'creating' && 'Creating…'}
          {phase === 'seeding' && `Seeding ${seedResults.length}/${findStarterPack(starterId)?.build(slug).length ?? 0}…`}
          {phase === 'idle' && (createdSlug ? 'Created' : 'Create')}
        </button>
      </div>

      {/* Quick-start fields. The schema-driven form below covers everything,
          but slug + display name + description are surfaced here so authors
          aren't hunting for them inside the generic form. */}
      <div className="card col" style={{ gap: 12 }}>
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Slug (URL id)</span>
          <input
            value={slug}
            onChange={(e) =>
              setDraft({ ...draft, data: { ...draft.data, gameId: e.target.value } })
            }
            placeholder="my-awesome-game"
            style={{ maxWidth: 320 }}
            disabled={busy || !!createdSlug}
          />
          {slugError && <span className="error-text" style={{ fontSize: 12 }}>{slugError}</span>}
        </label>
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Display name</span>
          <input
            value={draft.data.displayName ?? ''}
            onChange={(e) =>
              setDraft({ ...draft, data: { ...draft.data, displayName: e.target.value } })
            }
            placeholder="My Awesome Game"
            style={{ maxWidth: 480 }}
            disabled={busy || !!createdSlug}
          />
          {displayNameError && (
            <span className="error-text" style={{ fontSize: 12 }}>{displayNameError}</span>
          )}
        </label>
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Description</span>
          <textarea
            value={draft.data.description ?? ''}
            onChange={(e) =>
              setDraft({
                ...draft,
                data: { ...draft.data, description: e.target.value || undefined },
              })
            }
            placeholder="One-paragraph elevator pitch (optional)."
            rows={3}
            disabled={busy || !!createdSlug}
          />
        </label>
      </div>

      <div className="card col" style={{ gap: 8 }}>
        <div style={{ fontWeight: 600 }}>Starter pack</div>
        <div className="muted" style={{ fontSize: 12 }}>
          Optional. After the manifest is created, these envelopes are POSTed
          into the new game so you start with editable references instead of
          empty schema forms. Each envelope is independent — you can edit or
          delete any of them later.
        </div>
        <label className="row" style={{ gap: 8, alignItems: 'flex-start' }}>
          <input
            type="radio"
            name="starter"
            checked={starterId === STARTER_NONE}
            onChange={() => setStarterId(STARTER_NONE)}
            disabled={busy || !!createdSlug}
            style={{ marginTop: 3 }}
          />
          <div className="col" style={{ gap: 2 }}>
            <span>Empty</span>
            <span className="muted" style={{ fontSize: 12 }}>
              Just the manifest. Add data files yourself.
            </span>
          </div>
        </label>
        {STARTER_PACKS.map((p) => (
          <label key={p.id} className="row" style={{ gap: 8, alignItems: 'flex-start' }}>
            <input
              type="radio"
              name="starter"
              checked={starterId === p.id}
              onChange={() => setStarterId(p.id)}
              disabled={busy || !!createdSlug}
              style={{ marginTop: 3 }}
            />
            <div className="col" style={{ gap: 2 }}>
              <span>{p.label}</span>
              <span className="muted" style={{ fontSize: 12 }}>{p.description}</span>
              <span className="muted" style={{ fontSize: 11 }}>{p.summary}</span>
            </div>
          </label>
        ))}
      </div>

      {errors.length > 0 && (
        <div className="errors-panel">
          <strong>Create failed.</strong>
          <ul>
            {errors.map((e, i) => (
              <li key={i}><code>{e.path}</code>: {e.message}</li>
            ))}
          </ul>
        </div>
      )}

      {seedResults.length > 0 && (
        <div className="card col" style={{ gap: 6 }}>
          <div style={{ fontWeight: 600 }}>
            Starter pack {failedSeeds.length === 0 ? 'seeded' : 'partial — see failures below'}
          </div>
          <ul style={{ margin: 0, paddingLeft: 20, fontSize: 12 }}>
            {seedResults.map((r, i) => (
              <li key={i} className={r.ok ? 'muted' : 'error-text'}>
                {r.ok ? '✓' : '✗'} {r.kind} · <code>{r.id}</code>
                {r.message && <> — {r.message}</>}
              </li>
            ))}
          </ul>
          {createdSlug && failedSeeds.length > 0 && (
            <div className="muted" style={{ fontSize: 12, marginTop: 6 }}>
              The game exists; you can <Link to={`/arcade/games/${encodeURIComponent(createdSlug)}`}>open it</Link> and
              re-add the failed envelopes by hand, or fix the issue and re-run create on a different slug.
            </div>
          )}
        </div>
      )}

      {/* Full schema-driven form for the remaining manifest fields. Same
          editor authors will see when they later edit the manifest. */}
      <div className="card">
        <Editor
          schema={schemaQ.data as object}
          value={draft.data}
          onChange={(next) => setDraft({ ...draft, data: next as ManifestData })}
          disabled={busy || !!createdSlug}
        />
      </div>

      <details className="card">
        <summary className="muted" style={{ cursor: 'pointer' }}>Raw envelope</summary>
        <pre style={{ margin: 0, marginTop: 8, fontSize: 12, overflow: 'auto', maxHeight: 320 }}>
          {JSON.stringify({ ...draft, id: slug }, null, 2)}
        </pre>
      </details>
    </div>
  );
}
