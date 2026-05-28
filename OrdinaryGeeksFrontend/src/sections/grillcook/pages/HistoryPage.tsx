import { useEffect, useMemo } from 'react';
import {
  Alert, Button, Card, CardContent, Chip, IconButton, LinearProgress,
  Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead,
  TableRow, Typography, Tooltip,
} from '@mui/material';
import DeleteIcon from '@mui/icons-material/Delete';
import RefreshIcon from '@mui/icons-material/Refresh';
import TrendingUpIcon from '@mui/icons-material/TrendingUp';
import TrendingDownIcon from '@mui/icons-material/TrendingDown';
import { useShallow } from 'zustand/react/shallow';
import {
  useGrillCookStore, selectCompletedSessions,
} from '../store/grillcookStore';
import { entryTitle, fmtMinutes, fmtTemp, methodLabel } from '../lib/format';

export function HistoryPage() {
  const refresh        = useGrillCookStore(s => s.refreshSessions);
  const status         = useGrillCookStore(s => s.sessionsStatus);
  const errorMsg       = useGrillCookStore(s => s.sessionsError);
  const completed      = useGrillCookStore(useShallow(selectCompletedSessions));
  const removeSession  = useGrillCookStore(s => s.removeSession);

  // Always refresh on mount — sessions are server-of-truth and other
  // devices may have logged cooks.
  useEffect(() => {
    if (status === 'idle') refresh();
  }, [status, refresh]);

  const sorted = useMemo(
    () => [...completed].sort((a, b) =>
      new Date(b.startedAt).getTime() - new Date(a.startedAt).getTime()
    ),
    [completed],
  );

  const onDelete = async (id: string) => {
    if (!confirm('Delete this session from history?')) return;
    try { await removeSession(id); }
    catch (err) { alert((err as Error).message); }
  };

  return (
    <Stack spacing={3}>
      <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ flexWrap: 'wrap', gap: 1 }}>
        <Typography variant="h5">Cook History</Typography>
        <Button size="small" startIcon={<RefreshIcon />} onClick={() => refresh()}>
          Refresh
        </Button>
      </Stack>

      {status === 'loading' && <LinearProgress />}
      {errorMsg && <Alert severity="error">{errorMsg}</Alert>}

      {sorted.length === 0 && status !== 'loading' && (
        <Card>
          <CardContent sx={{ textAlign: 'center', py: 4 }}>
            <Typography color="text.secondary">
              No completed cooks yet. Start one from the Cook Now tab — when you mark it done it'll show up here.
            </Typography>
          </CardContent>
        </Card>
      )}

      {sorted.length > 0 && (
        <TableContainer component={Paper}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Date</TableCell>
                <TableCell>Food</TableCell>
                <TableCell>Method</TableCell>
                <TableCell align="right">Target time</TableCell>
                <TableCell align="right">Actual time</TableCell>
                <TableCell align="right">Target temp</TableCell>
                <TableCell align="right">Actual temp</TableCell>
                <TableCell align="right">Internal</TableCell>
                <TableCell />
              </TableRow>
            </TableHead>
            <TableBody>
              {sorted.map(s => (
                <SessionRow key={s.id} session={s} onDelete={() => onDelete(s.id)} />
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Stack>
  );
}

// ── Row component with target/actual deltas ─────────────────────────────────

interface SessionRowProps {
  session: ReturnType<typeof selectCompletedSessions>[number];
  onDelete: () => void;
}

function SessionRow({ session: s, onDelete }: SessionRowProps) {
  // Color-code the actual values relative to the target. Cooking close to
  // target = neutral; off by a lot = a small visual flag, not an alarm.
  const timeDelta = s.targetTimeMinutes != null && s.actualTimeMinutes != null
    ? s.actualTimeMinutes - s.targetTimeMinutes : null;
  const tempDelta = s.targetTempF != null && s.actualTempF != null
    ? s.actualTempF - s.targetTempF : null;

  const dt = new Date(s.startedAt);

  return (
    <TableRow hover>
      <TableCell sx={{ whiteSpace: 'nowrap' }}>
        {dt.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })}
        <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
          {dt.toLocaleTimeString('en-US', { hour: 'numeric', minute: '2-digit' })}
        </Typography>
      </TableCell>
      <TableCell>{entryTitle({ food: s.food, cut: s.cut })}</TableCell>
      <TableCell>
        <Chip size="small" label={methodLabel(s.method)} variant="outlined" />
      </TableCell>
      <TableCell align="right">{fmtMinutes(s.targetTimeMinutes)}</TableCell>
      <TableCell align="right">
        <DeltaCell value={fmtMinutes(s.actualTimeMinutes)} delta={timeDelta} unit="min" />
      </TableCell>
      <TableCell align="right">{fmtTemp(s.targetTempF)}</TableCell>
      <TableCell align="right">
        <DeltaCell value={fmtTemp(s.actualTempF)} delta={tempDelta} unit="°F" />
      </TableCell>
      <TableCell align="right">{fmtTemp(s.actualInternalF)}</TableCell>
      <TableCell align="right">
        <IconButton size="small" color="error" onClick={onDelete} title="Delete">
          <DeleteIcon fontSize="small" />
        </IconButton>
      </TableCell>
    </TableRow>
  );
}

function DeltaCell({ value, delta, unit }: { value: string; delta: number | null; unit: string }) {
  if (delta === null || delta === 0) return <span>{value}</span>;
  const positive = delta > 0;
  return (
    <Stack direction="row" spacing={0.5} alignItems="center" justifyContent="flex-end">
      <span>{value}</span>
      <Tooltip title={`${positive ? '+' : ''}${delta} ${unit} vs target`}>
        {positive
          ? <TrendingUpIcon   sx={{ fontSize: 14, color: 'warning.main' }} />
          : <TrendingDownIcon sx={{ fontSize: 14, color: 'info.main'    }} />}
      </Tooltip>
    </Stack>
  );
}
