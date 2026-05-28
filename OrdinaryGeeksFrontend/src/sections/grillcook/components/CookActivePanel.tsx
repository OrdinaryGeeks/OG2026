import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Chip, Grid2 as Grid, MenuItem, Paper,
  Stack, TextField, Tooltip, Typography, LinearProgress,
} from '@mui/material';
import StopIcon from '@mui/icons-material/Stop';
import EditIcon from '@mui/icons-material/Edit';
import CloudDoneIcon from '@mui/icons-material/CloudDone';
import CloudSyncIcon from '@mui/icons-material/CloudSync';
import OutdoorGrillIcon from '@mui/icons-material/OutdoorGrill';
import {
  COOKING_METHODS, METHOD_LABELS,
  type CookSession, type CookingMethod,
  type UpdateCookSessionRequest, type EndCookSessionRequest,
} from '../types/models';
import { fmtClock, fmtMinutes, fmtTemp, methodLabel, entryTitle } from '../lib/format';
import { useElapsedSeconds } from '../lib/useElapsedSeconds';
import { useDebouncedEffect } from '../lib/useDebouncedEffect';

/**
 * Live cook surface. Big clock at top, target-vs-actual grid below, edit-on-
 * the-fly with debounced PATCH, "Mark done" button that captures final actuals.
 *
 * Auto-save behavior:
 *   - Text/number field changes are committed via PATCH 1.5s after typing stops.
 *   - On "Mark done", any pending debounce is cancelled and the actuals are
 *     written as part of the end request (single round-trip).
 *
 * The clock keeps ticking even on flaky networks — it's pure clock arithmetic
 * against the server-recorded startedAt timestamp. Network failures only block
 * saves, not the timer.
 */
export interface CookActivePanelProps {
  session: CookSession;
  onPatch: (req: UpdateCookSessionRequest) => Promise<void>;
  onEnd:   (req: EndCookSessionRequest)   => Promise<void>;
  onPostCookSave: (session: CookSession) => void;
}

interface ActualDraft {
  actualTemp:     string;
  actualInternal: string;
  notes:          string;
}

interface TargetDraft {
  food:        string;
  cut:         string;
  method:      CookingMethod;
  targetTime:  string;
  targetTemp:  string;
  targetInt:   string;
}

function actualsFromSession(s: CookSession): ActualDraft {
  return {
    actualTemp:     s.actualTempF     != null ? String(s.actualTempF)     : '',
    actualInternal: s.actualInternalF != null ? String(s.actualInternalF) : '',
    notes:          s.notes ?? '',
  };
}

function targetsFromSession(s: CookSession): TargetDraft {
  return {
    food:       s.food,
    cut:        s.cut ?? '',
    method:     s.method,
    targetTime: s.targetTimeMinutes != null ? String(s.targetTimeMinutes) : '',
    targetTemp: s.targetTempF       != null ? String(s.targetTempF)       : '',
    targetInt:  s.targetInternalF   != null ? String(s.targetInternalF)   : '',
  };
}

function parseNum(s: string): number | null {
  const t = s.trim();
  if (t === '') return null;
  const n = Number(t);
  return Number.isFinite(n) ? n : null;
}

type SaveState = 'idle' | 'saving' | 'saved' | 'error';

export function CookActivePanel(props: CookActivePanelProps) {
  const { session, onPatch, onEnd, onPostCookSave } = props;

  const active = session.endedAt === null;
  const elapsedSec = useElapsedSeconds(session.startedAt, active);

  // Target-time math: countdown + percent through the cook.
  const targetSec = (session.targetTimeMinutes ?? 0) * 60;
  const remainingSec = targetSec > 0 ? targetSec - elapsedSec : 0;
  const pctThrough = targetSec > 0 ? Math.min(150, (elapsedSec / targetSec) * 100) : 0;

  // Color tier — flips to "near" at ~85% and "past" at 100%.
  const tier: 'cool' | 'near' | 'past' = (() => {
    if (targetSec <= 0) return 'cool';
    if (elapsedSec >= targetSec) return 'past';
    if (elapsedSec / targetSec >= 0.85) return 'near';
    return 'cool';
  })();
  const tierColor = tier === 'past' ? '#c62828' : tier === 'near' ? '#ef6c00' : '#2e7d32';
  const tierLabel = tier === 'past' ? 'Past target — check it' :
                    tier === 'near' ? 'Approaching target' :
                                      targetSec > 0 ? 'On track' : 'No target set';

  // ── Editable target panel ──
  const [targets,   setTargets]   = useState<TargetDraft>(() => targetsFromSession(session));
  const [editTargets, setEditTargets] = useState(false);
  // When the session prop changes (e.g. after a server refresh), reset locals.
  useEffect(() => { setTargets(targetsFromSession(session)); }, [session.id, session.startedAt]); // eslint-disable-line react-hooks/exhaustive-deps

  // ── Editable actuals panel ──
  const [actuals, setActuals] = useState<ActualDraft>(() => actualsFromSession(session));
  useEffect(() => { setActuals(actualsFromSession(session)); }, [session.id]);

  // ── Save state surface ──
  const [save, setSave] = useState<SaveState>('idle');
  const [saveErr, setSaveErr] = useState('');

  // Debounced PATCH whenever the user edits an input. 1.5s feels like a
  // natural pause between fields when you're moving fast around the grill.
  useDebouncedEffect(() => {
    if (!active) return;
    void commitChanges();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [
    targets.food, targets.cut, targets.method,
    targets.targetTime, targets.targetTemp, targets.targetInt,
    actuals.actualTemp, actuals.actualInternal, actuals.notes,
  ], 1500);

  async function commitChanges() {
    const req: UpdateCookSessionRequest = {
      food:              targets.food,
      cut:               targets.cut.trim() === '' ? null : targets.cut.trim(),
      method:            targets.method,
      targetTimeMinutes: parseNum(targets.targetTime),
      targetTempF:       parseNum(targets.targetTemp),
      targetInternalF:   parseNum(targets.targetInt),
      actualTempF:       parseNum(actuals.actualTemp),
      actualInternalF:   parseNum(actuals.actualInternal),
      notes:             actuals.notes,
    };
    try {
      setSave('saving'); setSaveErr('');
      await onPatch(req);
      setSave('saved');
    } catch (e) {
      setSave('error');
      setSaveErr((e as Error).message ?? 'Save failed.');
    }
  }

  // ── End-cook flow ──
  const [endBusy, setEndBusy] = useState(false);
  const markDone = async () => {
    const ok = active ? confirm('Mark this cook as done?') : true;
    if (!ok) return;
    setEndBusy(true);
    try {
      const req: EndCookSessionRequest = {
        actualTimeMinutes: Math.max(1, Math.round(elapsedSec / 60)),
        actualTempF:       parseNum(actuals.actualTemp),
        actualInternalF:   parseNum(actuals.actualInternal),
        notes:             actuals.notes,
      };
      await onEnd(req);
      // Server has the final values now — bubble up so the page can show
      // the post-cook summary + "save what you learned" prompt.
      onPostCookSave({
        ...session,
        endedAt: new Date().toISOString(),
        actualTimeMinutes: req.actualTimeMinutes ?? null,
        actualTempF:       req.actualTempF ?? null,
        actualInternalF:   req.actualInternalF ?? null,
        notes:             req.notes ?? null,
      });
    } catch (e) {
      setSaveErr((e as Error).message ?? 'Could not mark done.');
    } finally {
      setEndBusy(false);
    }
  };

  return (
    <Stack spacing={2}>
      {/* Header — food + method + save status */}
      <Paper sx={{ p: 2 }}>
        <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ flexWrap: 'wrap', gap: 1 }}>
          <Stack direction="row" alignItems="center" spacing={1}>
            <OutdoorGrillIcon sx={{ color: 'secondary.main' }} />
            <Box>
              <Typography variant="h6" sx={{ fontWeight: 700, lineHeight: 1.1 }}>
                {entryTitle({ food: session.food, cut: session.cut })}
              </Typography>
              <Stack direction="row" spacing={0.75} alignItems="center" sx={{ mt: 0.5 }}>
                <Chip size="small" label={methodLabel(session.method)} variant="outlined" />
                {!active && <Chip size="small" label="Completed" color="success" />}
              </Stack>
            </Box>
          </Stack>
          <SaveBadge state={save} error={saveErr} />
        </Stack>
      </Paper>

      {/* Live clock + countdown */}
      <Paper sx={{ p: 3 }}>
        <Stack alignItems="center" spacing={1}>
          <Typography variant="caption" color="text.secondary" sx={{ letterSpacing: 1 }}>
            ELAPSED
          </Typography>
          <Typography variant="h2" sx={{ fontWeight: 800, fontVariantNumeric: 'tabular-nums', lineHeight: 1, color: tierColor }}>
            {fmtClock(elapsedSec)}
          </Typography>
          {targetSec > 0 && (
            <>
              <Typography variant="body2" sx={{ color: tierColor, fontWeight: 600 }}>
                {remainingSec >= 0
                  ? `${fmtClock(remainingSec)} until target`
                  : `${fmtClock(-remainingSec)} past target`}
              </Typography>
              <Box sx={{ width: '100%', maxWidth: 520, mt: 1 }}>
                <LinearProgress
                  variant="determinate"
                  value={Math.min(100, pctThrough)}
                  sx={{
                    height: 10, borderRadius: 1,
                    backgroundColor: 'action.hover',
                    '& .MuiLinearProgress-bar': { backgroundColor: tierColor },
                  }}
                />
              </Box>
              <Typography variant="caption" color="text.secondary">
                Target: {fmtMinutes(session.targetTimeMinutes)} · {tierLabel}
              </Typography>
            </>
          )}
          {targetSec === 0 && (
            <Typography variant="caption" color="text.secondary">
              No target time set — counting up only.
            </Typography>
          )}
        </Stack>
      </Paper>

      {/* Target vs actual panels */}
      <Grid container spacing={2}>
        <Grid size={{ xs: 12, md: 6 }}>
          <Paper sx={{ p: 2 }}>
            <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ mb: 1.5 }}>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>Targets</Typography>
              {active && (
                <Button size="small" startIcon={<EditIcon />} onClick={() => setEditTargets(v => !v)}>
                  {editTargets ? 'Done editing' : 'Edit'}
                </Button>
              )}
            </Stack>
            {!editTargets ? (
              <Stack spacing={0.75}>
                <Row label="Time"             value={fmtMinutes(session.targetTimeMinutes)} />
                <Row label="Surface temp"     value={fmtTemp(session.targetTempF)} />
                <Row label="Internal target"  value={fmtTemp(session.targetInternalF)} />
              </Stack>
            ) : (
              <Grid container spacing={1.5}>
                <Grid size={{ xs: 12, sm: 6 }}>
                  <TextField fullWidth size="small" label="Food"
                    value={targets.food} onChange={e => setTargets({ ...targets, food: e.target.value })} />
                </Grid>
                <Grid size={{ xs: 12, sm: 6 }}>
                  <TextField fullWidth size="small" label="Cut"
                    value={targets.cut} onChange={e => setTargets({ ...targets, cut: e.target.value })} />
                </Grid>
                <Grid size={{ xs: 12 }}>
                  <TextField fullWidth size="small" select label="Method"
                    value={targets.method}
                    onChange={e => setTargets({ ...targets, method: e.target.value as CookingMethod })}>
                    {COOKING_METHODS.map(m => (
                      <MenuItem key={m} value={m}>{METHOD_LABELS[m]}</MenuItem>
                    ))}
                  </TextField>
                </Grid>
                <Grid size={{ xs: 4 }}>
                  <TextField fullWidth size="small" type="number" label="Time (min)"
                    value={targets.targetTime}
                    onChange={e => setTargets({ ...targets, targetTime: e.target.value })} />
                </Grid>
                <Grid size={{ xs: 4 }}>
                  <TextField fullWidth size="small" type="number" label="Temp °F"
                    value={targets.targetTemp}
                    onChange={e => setTargets({ ...targets, targetTemp: e.target.value })} />
                </Grid>
                <Grid size={{ xs: 4 }}>
                  <TextField fullWidth size="small" type="number" label="Internal °F"
                    value={targets.targetInt}
                    onChange={e => setTargets({ ...targets, targetInt: e.target.value })} />
                </Grid>
              </Grid>
            )}
          </Paper>
        </Grid>

        <Grid size={{ xs: 12, md: 6 }}>
          <Paper sx={{ p: 2 }}>
            <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>Actuals (live)</Typography>
            <Grid container spacing={1.5}>
              <Grid size={{ xs: 6 }}>
                <TextField fullWidth size="small" type="number" label="Surface temp °F"
                  value={actuals.actualTemp}
                  onChange={e => setActuals({ ...actuals, actualTemp: e.target.value })}
                  disabled={!active} />
                {session.targetTempF != null && actuals.actualTemp !== '' && (
                  <DeltaHint actual={parseNum(actuals.actualTemp)} target={session.targetTempF} unit="°F" />
                )}
              </Grid>
              <Grid size={{ xs: 6 }}>
                <TextField fullWidth size="small" type="number" label="Internal °F"
                  value={actuals.actualInternal}
                  onChange={e => setActuals({ ...actuals, actualInternal: e.target.value })}
                  disabled={!active} />
                {session.targetInternalF != null && actuals.actualInternal !== '' && (
                  <DeltaHint actual={parseNum(actuals.actualInternal)} target={session.targetInternalF} unit="°F" />
                )}
              </Grid>
              <Grid size={{ xs: 12 }}>
                <TextField fullWidth size="small" label="Notes"
                  multiline rows={2}
                  value={actuals.notes}
                  onChange={e => setActuals({ ...actuals, notes: e.target.value })}
                  placeholder="Anything you want to remember next time."
                  disabled={!active} />
              </Grid>
            </Grid>
          </Paper>
        </Grid>
      </Grid>

      {/* End cook */}
      {active && (
        <Box sx={{ display: 'flex', justifyContent: 'flex-end' }}>
          <Button variant="contained" color="error" size="large"
            startIcon={<StopIcon />}
            onClick={markDone} disabled={endBusy}>
            {endBusy ? 'Saving…' : 'Mark done'}
          </Button>
        </Box>
      )}

      {!active && session.endedAt && (
        <Alert severity="success">
          Completed at {new Date(session.endedAt).toLocaleString()} —
          actual time {fmtMinutes(session.actualTimeMinutes)}.
        </Alert>
      )}
    </Stack>
  );
}

// ── Subcomponents ─────────────────────────────────────────────────────────

function Row({ label, value }: { label: string; value: string }) {
  return (
    <Stack direction="row" justifyContent="space-between">
      <Typography variant="body2" color="text.secondary">{label}</Typography>
      <Typography variant="body2" sx={{ fontWeight: 600 }}>{value}</Typography>
    </Stack>
  );
}

function DeltaHint({ actual, target, unit }: { actual: number | null; target: number; unit: string }) {
  if (actual == null) return null;
  const d = actual - target;
  if (d === 0) return <Typography variant="caption" sx={{ color: 'success.main' }}>On target.</Typography>;
  const sign = d > 0 ? '+' : '';
  const color = Math.abs(d) > 25 ? 'error.main' : 'text.secondary';
  return <Typography variant="caption" sx={{ color }}>{sign}{d} {unit} vs target.</Typography>;
}

function SaveBadge({ state, error }: { state: SaveState; error: string }) {
  if (state === 'error') {
    return (
      <Tooltip title={error || 'Save failed'}>
        <Chip icon={<CloudSyncIcon />} label="Save failed" color="error" size="small" variant="outlined" />
      </Tooltip>
    );
  }
  if (state === 'saving') return <Chip icon={<CloudSyncIcon />} label="Saving…" size="small" variant="outlined" />;
  if (state === 'saved')  return <Chip icon={<CloudDoneIcon />} label="Saved" size="small" color="success" variant="outlined" />;
  return null;
}
