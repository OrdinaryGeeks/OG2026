import { useEffect, useState, useCallback } from 'react';
import { Link as RouterLink, useNavigate } from 'react-router-dom';
import {
  Box, Button, Paper, Typography, Stack, Chip, TextField, MenuItem,
  ToggleButton, ToggleButtonGroup, Dialog, DialogTitle, DialogContent,
  DialogActions, Alert, CircularProgress,
} from '@mui/material';
import { listSessions, getSession, addEvent, closeSession } from '../api/client';
import type { SessionDetail } from '../types/models';
import { COMMON_GAMES } from '../types/models';
import { money, signedMoney, duration, netColor } from '../lib/format';

const QUICK = [5, 10, 25, 50, 100];

export function TableModePage() {
  const nav = useNavigate();
  const [detail, setDetail] = useState<SessionDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [game, setGame] = useState('Roulette');
  const [amount, setAmount] = useState(25);
  const [busy, setBusy] = useState(false);

  const [closeOpen, setCloseOpen] = useState(false);
  const [cashOut, setCashOut] = useState('');

  const findOpen = useCallback(() => {
    setLoading(true);
    listSessions({ status: 'Open', limit: 1 })
      .then(rows => rows[0] ? getSession(rows[0].id) : null)
      .then(setDetail)
      .catch(e => setError(e?.message ?? 'Failed to load.'))
      .finally(() => setLoading(false));
  }, []);
  useEffect(findOpen, [findOpen]);

  const reload = useCallback((id: string) => {
    getSession(id).then(setDetail).catch(() => {});
  }, []);

  async function tap(sign: 1 | -1) {
    if (!detail) return;
    setBusy(true);
    setError(null);
    try {
      await addEvent(detail.session.id, { game, amount: sign * Math.abs(amount), points: 0 });
      reload(detail.session.id);
    } catch (e: any) {
      setError(e?.response?.data?.error ?? e?.message ?? 'Failed to record.');
    } finally {
      setBusy(false);
    }
  }

  async function submitClose() {
    if (!detail) return;
    const c = Number(cashOut);
    if (!Number.isFinite(c) || c < 0) { setError('Cash-out must be zero or positive.'); return; }
    setBusy(true);
    try {
      await closeSession(detail.session.id, { cashOut: c });
      setCloseOpen(false);
      nav(`/casino/sessions/${detail.session.id}`);
    } catch (e: any) {
      setError(e?.response?.data?.error ?? e?.message ?? 'Failed to close.');
    } finally {
      setBusy(false);
    }
  }

  if (loading) return <Box sx={{ display: 'flex', justifyContent: 'center', py: 8 }}><CircularProgress /></Box>;

  if (!detail) {
    return (
      <Paper sx={{ p: 4, textAlign: 'center' }}>
        <Typography variant="h6" gutterBottom>No open session</Typography>
        <Typography color="text.secondary" sx={{ mb: 2 }}>
          Start a session first, then come back here to log wins and losses at the table.
        </Typography>
        <Button variant="contained" component={RouterLink} to="/casino/sessions">Start a session</Button>
      </Paper>
    );
  }

  const s = detail.session;

  return (
    <Stack spacing={3} sx={{ maxWidth: 560, mx: 'auto' }}>
      <Box sx={{ textAlign: 'center' }}>
        <Typography variant="body2" color="text.secondary">{s.casinoName}</Typography>
        <Typography variant="h2" sx={{ color: netColor(s.net), fontWeight: 800, my: 1 }}>
          {signedMoney(s.net)}
        </Typography>
        <Stack direction="row" spacing={1} justifyContent="center">
          <Chip label={`Buy-in ${money(s.buyIn)}`} size="small" />
          <Chip label={duration(s.durationMinutes)} size="small" />
          <Chip label={`${s.pointsEarned} pts`} size="small" />
          <Chip label={`${s.eventCount} plays`} size="small" />
        </Stack>
      </Box>

      {error && <Alert severity="error" onClose={() => setError(null)}>{error}</Alert>}

      <Paper sx={{ p: 2 }}>
        <Stack spacing={2}>
          <TextField label="Game" value={game} onChange={e => setGame(e.target.value)} select fullWidth>
            {COMMON_GAMES.map(g => <MenuItem key={g} value={g}>{g}</MenuItem>)}
          </TextField>

          <ToggleButtonGroup
            exclusive value={amount}
            onChange={(_, v) => v != null && setAmount(v)}
            fullWidth
          >
            {QUICK.map(q => <ToggleButton key={q} value={q}>${q}</ToggleButton>)}
          </ToggleButtonGroup>

          <TextField label="Bet amount" value={amount}
            onChange={e => setAmount(Math.max(0, Number(e.target.value) || 0))}
            type="number" fullWidth />

          <Stack direction="row" spacing={2}>
            <Button
              onClick={() => tap(1)} disabled={busy}
              variant="contained" color="success" fullWidth
              sx={{ py: 3, fontSize: '1.4rem', fontWeight: 800 }}
            >
              WIN +{money(amount)}
            </Button>
            <Button
              onClick={() => tap(-1)} disabled={busy}
              variant="contained" color="error" fullWidth
              sx={{ py: 3, fontSize: '1.4rem', fontWeight: 800 }}
            >
              LOSS -{money(amount)}
            </Button>
          </Stack>
        </Stack>
      </Paper>

      <Stack direction="row" spacing={2}>
        <Button component={RouterLink} to={`/casino/sessions/${s.id}`} fullWidth>View details</Button>
        <Button variant="outlined" onClick={() => setCloseOpen(true)} fullWidth>Cash out</Button>
      </Stack>

      <Dialog open={closeOpen} onClose={() => !busy && setCloseOpen(false)} fullWidth maxWidth="xs">
        <DialogTitle>Cash out &amp; close</DialogTitle>
        <DialogContent>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            Buy-in was {money(s.buyIn)}. Enter how much you're leaving with.
          </Typography>
          <TextField label="Cash-out" value={cashOut} onChange={e => setCashOut(e.target.value)}
            type="number" fullWidth autoFocus />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCloseOpen(false)} disabled={busy}>Cancel</Button>
          <Button onClick={submitClose} variant="contained" disabled={busy}>Close session</Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}
