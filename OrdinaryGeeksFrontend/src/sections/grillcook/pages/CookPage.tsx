import { useEffect, useState } from 'react';
import { useLocation, useNavigate, useParams } from 'react-router-dom';
import {
  Alert, Box, Button, Card, CardActionArea, CardContent, Chip, LinearProgress,
  Stack, Typography,
} from '@mui/material';
import OutdoorGrillIcon from '@mui/icons-material/OutdoorGrill';
import { useShallow } from 'zustand/react/shallow';
import {
  useGrillCookStore, selectActiveSessions,
} from '../store/grillcookStore';
import type { CookSession } from '../types/models';
import { entryTitle, fmtClock, methodLabel } from '../lib/format';
import { useElapsedSeconds } from '../lib/useElapsedSeconds';
import { CookStartPanel } from '../components/CookStartPanel';
import { CookActivePanel } from '../components/CookActivePanel';
import { PostCookPrompt } from '../components/PostCookPrompt';

/**
 * Routing:
 *   /grillcook/cook            → either Start panel OR active-list picker
 *   /grillcook/cook/:id        → live (or completed) session detail
 *
 * Behavior:
 *   - On / (no id), if there are 0 active sessions → show start panel.
 *   - On / (no id), if 1+ active → show list of active cooks; user picks.
 *   - Coming in via router state.fromEntryId pre-selects that card in start.
 *   - On /:id, fetch + render the active panel. After "Mark done" the
 *     post-cook prompt fires (offer to save as a new card).
 */
export function CookPage() {
  const nav      = useNavigate();
  const loc      = useLocation();
  const { id }   = useParams<{ id?: string }>();
  const fromEntryId = (loc.state as { fromEntryId?: string } | null)?.fromEntryId;

  // Load both lists once — the active picker needs sessions, the start
  // panel needs knowledge entries for "Cook this" pre-fill.
  const sessionsStatus    = useGrillCookStore(s => s.sessionsStatus);
  const refreshSessions   = useGrillCookStore(s => s.refreshSessions);
  const entriesStatus     = useGrillCookStore(s => s.entriesStatus);
  const refreshEntries    = useGrillCookStore(s => s.refreshEntries);
  const entries           = useGrillCookStore(s => s.entries);
  const active            = useGrillCookStore(useShallow(selectActiveSessions));
  const startSession      = useGrillCookStore(s => s.startSession);
  const patchSession      = useGrillCookStore(s => s.patchSession);
  const endSession        = useGrillCookStore(s => s.endSession);
  const addEntry          = useGrillCookStore(s => s.addEntry);
  const updateEntry       = useGrillCookStore(s => s.updateEntry);

  useEffect(() => {
    if (sessionsStatus === 'idle') refreshSessions();
    if (entriesStatus  === 'idle') refreshEntries();
  }, [sessionsStatus, entriesStatus, refreshSessions, refreshEntries]);

  // Post-cook prompt state — set when a session transitions to done.
  const [postCook, setPostCook] = useState<CookSession | null>(null);

  // ── Detail route: /cook/:id ──
  if (id) {
    return <CookDetailView
      id={id}
      onPatch={async (req) => { await patchSession(id, req); }}
      onEnd={async (req) => { await endSession(id, req); }}
      onPostCookSave={setPostCook}
      postCook={postCook}
      onClosePost={() => { setPostCook(null); nav('/grillcook/history'); }}
      linkedUserEntry={(s) => {
        if (!s.knowledgeEntryId) return null;
        const found = entries.find(e => e.id === s.knowledgeEntryId);
        return found && found.source === 'user' ? found : null;
      }}
      onCreateCard={async (req) => { await addEntry(req); }}
      onUpdateCard={async (cardId, req) => { await updateEntry(cardId, req); }}
    />;
  }

  // ── No id and exactly one active session: jump straight to it ──
  if (active.length === 1 && !fromEntryId) {
    return <Navigator to={`/grillcook/cook/${active[0].id}`} />;
  }

  // ── Multiple active: show picker, with "Start another" option ──
  if (active.length > 1 && !fromEntryId) {
    return (
      <Stack spacing={3}>
        <Typography variant="h5">Cook Now</Typography>
        <Alert severity="info">You have {active.length} cooks in progress. Pick one to open.</Alert>
        <Stack spacing={1.5}>
          {active.map(s => <ActiveSessionTile key={s.id} session={s} onOpen={() => nav(`/grillcook/cook/${s.id}`)} />)}
        </Stack>
        <Box>
          <Button variant="outlined" onClick={() => nav('/grillcook/cook', { state: { fromEntryId: undefined, forceStart: true } })}>
            Start another cook
          </Button>
        </Box>
      </Stack>
    );
  }

  // ── No active cooks (or user explicitly asked to start another) ──
  return (
    <Stack spacing={3}>
      <Typography variant="h5">Cook Now</Typography>
      {(sessionsStatus === 'loading' || entriesStatus === 'loading') && <LinearProgress />}
      <CookStartPanel
        initialEntryId={fromEntryId ?? null}
        onStart={async (req) => {
          const created = await startSession(req);
          nav(`/grillcook/cook/${created.id}`, { replace: true });
        }}
      />
    </Stack>
  );
}

// ── Detail view ────────────────────────────────────────────────────────────

interface CookDetailViewProps {
  id: string;
  onPatch: (req: import('../types/models').UpdateCookSessionRequest) => Promise<void>;
  onEnd:   (req: import('../types/models').EndCookSessionRequest)    => Promise<void>;
  onPostCookSave: (s: CookSession) => void;
  postCook: CookSession | null;
  onClosePost: () => void;
  linkedUserEntry: (s: CookSession) => import('../types/models').KnowledgeEntry | null;
  onCreateCard: (req: import('../types/models').CreateKnowledgeRequest) => Promise<void>;
  onUpdateCard: (id: string, req: import('../types/models').CreateKnowledgeRequest) => Promise<void>;
}

function CookDetailView(props: CookDetailViewProps) {
  const { id, onPatch, onEnd, onPostCookSave, postCook, onClosePost,
          linkedUserEntry, onCreateCard, onUpdateCard } = props;

  const session = useGrillCookStore(s => s.sessions.find(x => x.id === id) ?? null);
  const sessionsStatus = useGrillCookStore(s => s.sessionsStatus);
  const refresh = useGrillCookStore(s => s.refreshSessions);

  // If the session isn't in cache yet, try a refresh.
  useEffect(() => {
    if (!session && sessionsStatus !== 'loading') refresh();
  }, [session, sessionsStatus, refresh]);

  if (!session) {
    return (
      <Stack spacing={2}>
        {sessionsStatus === 'loading' && <LinearProgress />}
        <Alert severity="info">Loading session…</Alert>
      </Stack>
    );
  }

  return (
    <>
      <CookActivePanel
        session={session}
        onPatch={onPatch}
        onEnd={onEnd}
        onPostCookSave={onPostCookSave}
      />
      {postCook && (
        <PostCookPrompt
          open={true}
          onClose={onClosePost}
          session={postCook}
          linkedUserEntry={linkedUserEntry(postCook)}
          onCreateCard={onCreateCard}
          onUpdateCard={onUpdateCard}
        />
      )}
    </>
  );
}

// ── Helpers ────────────────────────────────────────────────────────────────

/** Renders a single active-session card with a live "elapsed" badge. */
function ActiveSessionTile({ session, onOpen }: { session: CookSession; onOpen: () => void }) {
  const elapsed = useElapsedSeconds(session.startedAt, session.endedAt === null);
  return (
    <Card>
      <CardActionArea onClick={onOpen}>
        <CardContent>
          <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ flexWrap: 'wrap', gap: 1 }}>
            <Stack direction="row" alignItems="center" spacing={1}>
              <OutdoorGrillIcon sx={{ color: 'secondary.main' }} />
              <Box>
                <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                  {entryTitle({ food: session.food, cut: session.cut })}
                </Typography>
                <Chip size="small" label={methodLabel(session.method)} variant="outlined" />
              </Box>
            </Stack>
            <Typography variant="h6" sx={{ fontFamily: 'monospace', fontVariantNumeric: 'tabular-nums', color: 'secondary.main' }}>
              {fmtClock(elapsed)}
            </Typography>
          </Stack>
        </CardContent>
      </CardActionArea>
    </Card>
  );
}

/** Tiny imperative redirect — avoids importing Navigate just to do one push. */
function Navigator({ to }: { to: string }) {
  const nav = useNavigate();
  useEffect(() => { nav(to, { replace: true }); }, [nav, to]);
  return null;
}
