import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { dataFilesApi, gamesApi, schemasApi } from '@arcade/api/endpoints';
import type { Envelope, EnvelopeSummary, KindName } from '@arcade/types/api';
import { ApiError } from '@arcade/api/client';
import { useAuthStore as useArcadeStore } from '@arcade/auth/store';

const SLUG_RE = /^[a-z0-9](?:[a-z0-9-]{0,62}[a-z0-9])?$/;
const COPY_PAGE_SIZE = 200;

interface ManifestData {
  gameId?: string;
  displayName?: string;
  description?: string;
  supportedModes?: string[];
  [key: string]: unknown;
}

export function GameDetailPage() {
  const { gameSlug = '' } = useParams<{ gameSlug: string }>();
  const isAdmin = useArcadeStore((s) => s.user?.isAdmin ?? false);

  const game = useQuery({
    queryKey: ['game', gameSlug],
    queryFn: () => gamesApi.get(gameSlug),
    enabled: !!gameSlug,
  });

  const kinds = useQuery({
    queryKey: ['kinds'],
    queryFn: () => schemasApi.kinds(),
    staleTime: Infinity,
  });

  if (!gameSlug) return null;
  if (game.isLoading) return <div className="muted">Loading…</div>;
  if (game.error) return <div className="error-text">{(game.error as Error).message}</div>;
  if (!game.data) return null;

  const data = game.data.data as ManifestData;

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <div className="col" style={{ gap: 2, flex: 1 }}>
          <h2 style={{ margin: 0 }}>{data.displayName ?? gameSlug}</h2>
          <div className="muted">{game.data.kind} · v{game.data.version}</div>
        </div>
        {isAdmin && <DuplicateGameControl source={game.data as Envelope<ManifestData>} sourceSlug={gameSlug} />}
      </div>

      <div className="card">
        <div className="muted" style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: '0.06em' }}>
          Description
        </div>
        <div>{data.description ?? <span className="muted">No description.</span>}</div>
      </div>

      <div className="card">
        <div className="row" style={{ marginBottom: 12 }}>
          <h3 style={{ margin: 0 }}>Data files</h3>
        </div>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(180px, 1fr))', gap: 8 }}>
          {kinds.data?.map((k) => (
            <Link
              key={k.kind}
              to={`/games/${gameSlug}/datafiles/${k.kind}`}
              className="card"
              style={{ textAlign: 'center', color: 'inherit' }}
            >
              {k.kind}
            </Link>
          ))}
        </div>
      </div>
    </div>
  );
}

interface DuplicateGameControlProps {
  source: Envelope<ManifestData>;
  sourceSlug: string;
}

interface CopyResult {
  kind: string;
  id: string;
  ok: boolean;
  message?: string;
}

type Phase = 'closed' | 'idle' | 'creating' | 'copying' | 'done';

function DuplicateGameControl({ source, sourceSlug }: DuplicateGameControlProps) {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [phase, setPhase] = useState<Phase>('closed');
  const [newSlug, setNewSlug] = useState('');
  const [newName, setNewName] = useState('');
  const [progress, setProgress] = useState({ copied: 0, total: 0 });
  const [results, setResults] = useState<CopyResult[]>([]);
  const [createError, setCreateError] = useState<string | null>(null);

  if (phase === 'closed') {
    return (
      <button
        onClick={() => {
          const baseSlug = (source.data.gameId ?? sourceSlug) || sourceSlug;
          const baseName = source.data.displayName ?? sourceSlug;
          setNewSlug(`${baseSlug}-copy`);
          setNewName(`${baseName} (copy)`);
          setResults([]);
          setProgress({ copied: 0, total: 0 });
          setCreateError(null);
          setPhase('idle');
        }}
      >
        Duplicate
      </button>
    );
  }

  const slugError =
    newSlug.length === 0
      ? 'Slug is required.'
      : !SLUG_RE.test(newSlug)
      ? 'Lowercase letters, digits, and hyphens only (max 64).'
      : newSlug === sourceSlug
      ? 'New slug must differ from the source.'
      : null;
  const nameError = newName.trim() === '' ? 'Display name is required.' : null;

  const busy = phase === 'creating' || phase === 'copying';
  const failed = results.filter((r) => !r.ok);

  async function runDuplicate() {
    setCreateError(null);
    setResults([]);
    if (slugError || nameError) return;

    setPhase('creating');
    try {
      const newManifest: Envelope<ManifestData> = {
        ...source,
        id: newSlug,
        gameId: null,
        data: {
          ...source.data,
          gameId: newSlug,
          displayName: newName,
        },
      };
      await gamesApi.create(newManifest);
      qc.invalidateQueries({ queryKey: ['games'] });
    } catch (err) {
      setPhase('idle');
      setCreateError(
        err instanceof ApiError
          ? err.message + (err.details ? ' — ' + err.details.map((d) => `${d.path}: ${d.message}`).join('; ') : '')
          : (err as Error).message,
      );
      return;
    }

    // Page through every data file in the source game. Pagination is
    // server-side; we stop when a page comes back shorter than the page
    // size. Each summary needs a follow-up GET to retrieve the full
    // envelope data since list only returns the summary projection.
    setPhase('copying');
    const summaries: EnvelopeSummary[] = [];
    let page = 1;
    while (true) {
      let pageResult;
      try {
        pageResult = await dataFilesApi.list(sourceSlug, { page, pageSize: COPY_PAGE_SIZE });
      } catch (err) {
        setResults((prev) => [
          ...prev,
          {
            kind: '(list)',
            id: `page ${page}`,
            ok: false,
            message: err instanceof ApiError ? err.message : (err as Error).message,
          },
        ]);
        break;
      }
      summaries.push(...pageResult.items);
      if (pageResult.items.length < COPY_PAGE_SIZE) break;
      page += 1;
    }

    setProgress({ copied: 0, total: summaries.length });

    const accum: CopyResult[] = [];
    let copied = 0;
    for (const s of summaries) {
      try {
        const full = await dataFilesApi.get(sourceSlug, s.kind as KindName, s.envelopeId);
        const cloned: Envelope = { ...full, gameId: newSlug, version: 1 };
        await dataFilesApi.create(newSlug, cloned);
        accum.push({ kind: s.kind, id: s.envelopeId, ok: true });
      } catch (err) {
        accum.push({
          kind: s.kind,
          id: s.envelopeId,
          ok: false,
          message:
            err instanceof ApiError
              ? err.message + (err.details ? ' — ' + err.details.map((d) => `${d.path}: ${d.message}`).join('; ') : '')
              : (err as Error).message,
        });
      }
      copied += 1;
      setProgress({ copied, total: summaries.length });
      setResults([...accum]);
    }

    qc.invalidateQueries({ queryKey: ['datafiles', newSlug] });
    setPhase('done');
  }

  return (
    <div className="card col" style={{ gap: 8, minWidth: 320 }}>
      <div className="row">
        <strong style={{ flex: 1 }}>Duplicate game</strong>
        <button onClick={() => setPhase('closed')} disabled={busy}>
          {phase === 'done' ? 'Close' : 'Cancel'}
        </button>
      </div>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">New slug</span>
        <input
          value={newSlug}
          onChange={(e) => setNewSlug(e.target.value)}
          disabled={busy || phase === 'done'}
          placeholder="my-game-copy"
        />
        {slugError && <span className="error-text" style={{ fontSize: 12 }}>{slugError}</span>}
      </label>

      <label className="col" style={{ gap: 2, fontSize: 12 }}>
        <span className="muted">New display name</span>
        <input
          value={newName}
          onChange={(e) => setNewName(e.target.value)}
          disabled={busy || phase === 'done'}
        />
        {nameError && <span className="error-text" style={{ fontSize: 12 }}>{nameError}</span>}
      </label>

      {createError && (
        <div className="error-text" style={{ fontSize: 12 }}>
          Manifest create failed: {createError}
        </div>
      )}

      {phase === 'copying' && (
        <div className="muted" style={{ fontSize: 12 }}>
          Copying envelopes… {progress.copied}/{progress.total}
        </div>
      )}

      {results.length > 0 && (
        <details open={failed.length > 0}>
          <summary className="muted" style={{ fontSize: 12, cursor: 'pointer' }}>
            {phase === 'done' ? 'Copy report' : 'Copy progress'}{' '}
            ({results.length - failed.length}/{results.length} OK)
          </summary>
          <ul style={{ margin: '6px 0 0', paddingLeft: 20, fontSize: 12, maxHeight: 220, overflow: 'auto' }}>
            {results.map((r, i) => (
              <li key={i} className={r.ok ? 'muted' : 'error-text'}>
                {r.ok ? '✓' : '✗'} {r.kind} · <code>{r.id}</code>
                {r.message && <> — {r.message}</>}
              </li>
            ))}
          </ul>
        </details>
      )}

      <div className="row">
        <div className="spacer" />
        {phase === 'done' ? (
          <button
            className="primary"
            onClick={() => navigate(`/games/${encodeURIComponent(newSlug)}`)}
          >
            Open {newSlug}
          </button>
        ) : (
          <button
            className="primary"
            onClick={runDuplicate}
            disabled={busy || !!slugError || !!nameError}
          >
            {phase === 'creating' && 'Creating manifest…'}
            {phase === 'copying' && `Copying ${progress.copied}/${progress.total}…`}
            {phase === 'idle' && 'Duplicate'}
          </button>
        )}
      </div>
    </div>
  );
}
