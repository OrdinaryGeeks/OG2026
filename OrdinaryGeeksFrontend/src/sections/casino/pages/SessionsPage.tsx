import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Box, Button, Paper, Typography, Stack, Table, TableBody, TableCell,
  TableHead, TableRow, Chip, Dialog, DialogTitle, DialogContent, DialogActions,
  TextField, MenuItem, Alert, CircularProgress,
} from '@mui/material';
import { listSessions, startSession } from '../api/client';
import type { SessionSummary } from '../types/models';
import { COMMON_GAMES } from '../types/models';
import { money, signedMoney, duration, netColor } from '../lib/format';

export function SessionsPage() {
  const nav = useNavigate();
  const [sessions, setSessions] = useState<SessionSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [open, setOpen] = useState(false);
  const [casinoName, setCasinoName] = useState('');
  const [buyIn, setBuyIn] = useState('');
  const [primaryGame, setPrimaryGame] = useState('');
  const [notes, setNotes] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  function reload() {
    setLoading(true);
    listSessions({ limit: 100 })
      .then(setSessions)
      .catch(e => setError(e?.message ?? 'Failed to load sessions'))
      .finally(() => setLoading(false));
  }
  useEffect(reload, []);

  async function submit() {
    const amount = Number(buyIn);
    if (!casinoName.trim()) { setFormError('Casino name is required.'); return; }
    if (!Number.isFinite(amount) || amount < 0) { setFormError('Buy-in must be a positive number.'); return; }
    setSubmitting(true);
    setFormError(null);
    try {
      const created = await startSession({
        casinoName: casinoName.trim(),
        buyIn: amount,
        primaryGame: primaryGame || null,
        notes: notes.trim() || null,
      });
      setOpen(false);
      setCasinoName(''); setBuyIn(''); setPrimaryGame(''); setNotes('');
      nav(`/casino/sessions/${created.id}`);
    } catch (e: any) {
      setFormError(e?.response?.data?.error ?? e?.message ?? 'Failed to start session.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <Stack spacing={3}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="h4">Sessions</Typography>
        <Button variant="contained" onClick={() => setOpen(true)}>New session</Button>
      </Box>

      {error && <Alert severity="error">{error}</Alert>}

      {loading ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 8 }}><CircularProgress /></Box>
      ) : sessions.length === 0 ? (
        <Paper sx={{ p: 4, textAlign: 'center' }}>
          <Typography color="text.secondary">No sessions yet. Start one to begin tracking.</Typography>
        </Paper>
      ) : (
        <Paper sx={{ overflowX: 'auto' }}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Casino</TableCell>
                <TableCell>Game</TableCell>
                <TableCell>Started</TableCell>
                <TableCell align="right">Time</TableCell>
                <TableCell align="right">Buy-in</TableCell>
                <TableCell align="right">Cash-out</TableCell>
                <TableCell align="right">Net</TableCell>
                <TableCell align="right">Points</TableCell>
                <TableCell>Status</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {sessions.map(s => (
                <TableRow key={s.id} hover sx={{ cursor: 'pointer' }}
                  onClick={() => nav(`/casino/sessions/${s.id}`)}>
                  <TableCell>{s.casinoName}</TableCell>
                  <TableCell>{s.primaryGame ?? '—'}</TableCell>
                  <TableCell>{new Date(s.startedAt).toLocaleDateString()}</TableCell>
                  <TableCell align="right">{duration(s.durationMinutes)}</TableCell>
                  <TableCell align="right">{money(s.buyIn)}</TableCell>
                  <TableCell align="right">{s.cashOut == null ? '—' : money(s.cashOut)}</TableCell>
                  <TableCell align="right" sx={{ color: netColor(s.net), fontWeight: 600 }}>{signedMoney(s.net)}</TableCell>
                  <TableCell align="right">{s.pointsEarned}</TableCell>
                  <TableCell>
                    <Chip size="small" label={s.status}
                      color={s.status === 'Open' ? 'primary' : 'default'} />
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </Paper>
      )}

      <Dialog open={open} onClose={() => !submitting && setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>Start a new session</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            {formError && <Alert severity="error">{formError}</Alert>}
            <TextField label="Casino" value={casinoName} onChange={e => setCasinoName(e.target.value)}
              fullWidth autoFocus required />
            <TextField label="Buy-in (how much you brought)" value={buyIn}
              onChange={e => setBuyIn(e.target.value)} type="number" fullWidth required
              slotProps={{ input: { startAdornment: <Box component="span" sx={{ mr: 0.5 }}>$</Box> } }} />
            <TextField label="Primary game" value={primaryGame} onChange={e => setPrimaryGame(e.target.value)}
              select fullWidth>
              <MenuItem value="">(none)</MenuItem>
              {COMMON_GAMES.map(g => <MenuItem key={g} value={g}>{g}</MenuItem>)}
            </TextField>
            <TextField label="Notes" value={notes} onChange={e => setNotes(e.target.value)}
              fullWidth multiline rows={2} />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)} disabled={submitting}>Cancel</Button>
          <Button onClick={submit} variant="contained" disabled={submitting}>Start</Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}
