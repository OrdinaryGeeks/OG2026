import { useCallback, useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { dataFilesApi, schemasApi } from '@arcade/api/endpoints';
import type { Envelope, KindName } from '@arcade/types/api';
import { ApiError } from '@arcade/api/client';
import { editorKind, pickEditor } from '@arcade/editors/registry';
import { ExtensionsCard } from '@arcade/components/forms/ExtensionsCard';

interface Props {
  mode: 'create' | 'edit';
}

/**
 * Single page for both creating new envelopes and editing existing ones.
 * The kind is in the URL; the schema drives which editor renders.
 *
 * The data flow in `edit` mode:
 *   1. Fetch the kind schema (cached forever).
 *   2. Fetch the envelope.
 *   3. Hold a copy in local state ("draft").
 *   4. The editor calls onChange(newData) → we update the draft.
 *   5. Save: PUT the full envelope; on 409 conflict (version mismatch),
 *      surface the error and let the user reload.
 */
export function DataFileEditPage({ mode }: Props) {
  const { gameSlug = '', kind = '', envelopeId } = useParams<{
    gameSlug: string; kind: KindName; envelopeId?: string;
  }>();
  const navigate = useNavigate();
  const qc = useQueryClient();

  // Schemas: cached forever (Infinity staleTime).
  const schemaQ = useQuery({
    queryKey: ['schema', kind],
    queryFn: () => schemasApi.kind(kind as KindName),
    enabled: !!kind,
    staleTime: Infinity,
  });

  // Existing envelope: only when editing.
  const envQ = useQuery({
    queryKey: ['datafile', gameSlug, kind, envelopeId],
    queryFn: () => dataFilesApi.get(gameSlug, kind as KindName, envelopeId!),
    enabled: mode === 'edit' && !!gameSlug && !!kind && !!envelopeId,
    staleTime: 0,
  });

  // Local draft envelope.
  const [draft, setDraft] = useState<Envelope | null>(null);
  const [errors, setErrors] = useState<Array<{ path: string; message: string }>>([]);
  const [savedAt, setSavedAt] = useState<Date | null>(null);

  // Pending parse error from the ExtensionsCard textarea, if any. When
  // non-null we block save — saving would silently discard the in-flight
  // edit because the card's onChange only fires on successful parses.
  const [extensionsParseError, setExtensionsParseError] = useState<string | null>(null);
  const handleExtensionsParseError = useCallback((err: string | null) => {
    setExtensionsParseError(err);
  }, []);

  // Initialize the draft once the envelope (or schema, for create) is ready.
  useEffect(() => {
    if (mode === 'edit' && envQ.data) {
      setDraft(envQ.data);
    } else if (mode === 'create' && schemaQ.data && !draft) {
      setDraft({
        $schema: 'arcadeforge.v1',
        kind: kind as KindName,
        id: '',
        version: 1,
        gameId: gameSlug,
        data: {},
      });
    }
    // We deliberately do not include `draft` in deps; we only seed once.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [mode, envQ.data, schemaQ.data, kind, gameSlug]);

  const saveMut = useMutation({
    mutationFn: async (env: Envelope) => {
      if (mode === 'create') {
        return await dataFilesApi.create(gameSlug, env);
      }
      return await dataFilesApi.update(gameSlug, kind as KindName, env.id, env);
    },
    onSuccess: (saved) => {
      setSavedAt(new Date());
      setErrors([]);
      setDraft(saved);
      qc.invalidateQueries({ queryKey: ['datafiles', gameSlug, kind] });
      qc.invalidateQueries({ queryKey: ['datafile', gameSlug, kind, saved.id] });
      if (mode === 'create') {
        navigate(`/games/${gameSlug}/datafiles/${kind}/${encodeURIComponent(saved.id)}`, { replace: true });
      }
    },
    onError: (err) => {
      if (err instanceof ApiError) {
        setErrors(err.details ?? [{ path: '$', message: err.message }]);
      } else {
        setErrors([{ path: '$', message: (err as Error).message }]);
      }
    },
  });

  const Editor = useMemo(() => pickEditor(kind as KindName), [kind]);
  const editorLabel = editorKind(kind as KindName);

  if (!gameSlug || !kind) return null;

  const loading =
    schemaQ.isLoading || (mode === 'edit' && envQ.isLoading) || (!draft && !schemaQ.error && !envQ.error);

  if (loading) return <div className="muted">Loading editor…</div>;

  if (schemaQ.error) return <div className="error-text">Failed to load schema: {(schemaQ.error as Error).message}</div>;
  if (mode === 'edit' && envQ.error) return <div className="error-text">Failed to load envelope: {(envQ.error as Error).message}</div>;
  if (!draft || !schemaQ.data) return null;

  const onSave = () => {
    if (!draft.id || draft.id.trim() === '') {
      setErrors([{ path: 'id', message: 'Envelope id is required.' }]);
      return;
    }
    if (extensionsParseError) {
      // Defense in depth: the Save button is also disabled while a parse
      // error is present, but a keyboard submit or programmatic call would
      // bypass the disabled state. The error message names the field so
      // authors don't have to hunt for it.
      setErrors([{
        path: 'data.xExtensions',
        message: `Fix the JSON in "Game-specific extensions" before saving: ${extensionsParseError}`,
      }]);
      return;
    }
    saveMut.mutate(draft);
  };

  const onReload = () => {
    if (mode === 'edit') void envQ.refetch();
  };

  return (
    <div className="col" style={{ gap: 16 }}>
      <div className="row">
        <div className="col" style={{ gap: 2 }}>
          <div className="muted" style={{ fontSize: 12 }}>
            <Link to={`/games/${gameSlug}/datafiles/${kind}`}>← {kind}</Link>
            {' · '}
            <span>
              {editorLabel === 'specialty' && 'Specialty editor'}
              {editorLabel === 'scaffold' && 'Scaffold (generic form)'}
              {editorLabel === 'generic' && 'Generic editor'}
            </span>
          </div>
          <h2 style={{ margin: 0 }}>
            {mode === 'create' ? `New ${kind}` : draft.id}
          </h2>
        </div>
        <div className="spacer" />
        {savedAt && (
          <span className="muted" style={{ fontSize: 12 }}>
            Saved {savedAt.toLocaleTimeString()}
          </span>
        )}
        {mode === 'edit' && (
          <button onClick={onReload} disabled={envQ.isFetching}>
            Reload
          </button>
        )}
        <button
          className="primary"
          onClick={onSave}
          disabled={saveMut.isPending || !!extensionsParseError}
          title={extensionsParseError
            ? 'Fix the JSON in "Game-specific extensions" before saving.'
            : undefined}
        >
          {saveMut.isPending ? 'Saving…' : (mode === 'create' ? 'Create' : 'Save')}
        </button>
      </div>

      {/* Envelope-level fields — id, name, tags. Version is shown but not editable. */}
      <div className="card row" style={{ flexWrap: 'wrap', gap: 12 }}>
        <label className="col" style={{ gap: 2, fontSize: 12 }}>
          <span className="muted">Envelope id</span>
          <input
            value={draft.id}
            onChange={(e) => setDraft({ ...draft, id: e.target.value })}
            disabled={mode === 'edit'}
            placeholder="slug or guid"
            style={{ minWidth: 220 }}
          />
        </label>
        <label className="col" style={{ gap: 2, fontSize: 12, flex: 1 }}>
          <span className="muted">Display name</span>
          <input
            value={draft.name ?? ''}
            onChange={(e) => setDraft({ ...draft, name: e.target.value || null })}
            placeholder="optional"
          />
        </label>
        <label className="col" style={{ gap: 2, fontSize: 12, width: 100 }}>
          <span className="muted">Version</span>
          <input value={draft.version} disabled />
        </label>
      </div>

      {errors.length > 0 && (
        <div className="errors-panel">
          <strong>Save failed.</strong>
          <ul>
            {errors.map((e, i) => (
              <li key={i}><code>{e.path}</code>: {e.message}</li>
            ))}
          </ul>
          {saveMut.error instanceof ApiError && saveMut.error.isVersionConflict && (
            <div style={{ marginTop: 6 }}>
              The server's copy is newer than yours. Click <strong>Reload</strong> to pull the latest, then re-apply your changes.
            </div>
          )}
        </div>
      )}

      <div className="card">
        <Editor
          schema={schemaQ.data as object}
          value={draft.data}
          onChange={(next) => setDraft({ ...draft, data: next })}
          disabled={saveMut.isPending}
          gameSlug={gameSlug}
          envelopeId={envelopeId}
        />
      </div>

      {/*
        Generic xExtensions editor. Lives outside the kind-specific
        Editor so every envelope kind gets it for free — no per-editor
        wiring. Edits draft.data.xExtensions; the server's schema
        validator allows this field on every kind.
      */}
      <ExtensionsCard
        value={(draft.data as { xExtensions?: Record<string, unknown> } | null | undefined)?.xExtensions}
        disabled={saveMut.isPending}
        onChange={(next) => {
          const data = (draft.data ?? {}) as Record<string, unknown>;
          if (next === undefined) {
            const { xExtensions: _omit, ...rest } = data;
            setDraft({ ...draft, data: rest });
          } else {
            setDraft({ ...draft, data: { ...data, xExtensions: next } });
          }
        }}
        onParseErrorChange={handleExtensionsParseError}
      />

      {/* Raw JSON peek — useful while iterating; toggle to keep things tidy. */}
      <details className="card">
        <summary className="muted" style={{ cursor: 'pointer' }}>Raw envelope</summary>
        <pre style={{ margin: 0, marginTop: 8, fontSize: 12, overflow: 'auto', maxHeight: 320 }}>
          {JSON.stringify(draft, null, 2)}
        </pre>
      </details>
    </div>
  );
}
