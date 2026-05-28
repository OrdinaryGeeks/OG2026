import { useEffect, useState, useCallback } from 'react';
import { useParams, useNavigate, Link as RouterLink } from 'react-router-dom';
import {
  Box, Button, Paper, Typography, Stack, Grid2 as Grid, Chip, Divider,
  List, ListItem, ListItemText, IconButton, Dialog, DialogTitle, DialogContent,
  DialogActions, TextField, MenuItem, ToggleButton, ToggleButtonGroup,
  Alert, CircularProgress,
} from '@mui/material';
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline';
import { getSession, addEvent, closeSession, deleteEvent, deleteSession } from '../api/client';
import type { SessionDetail } from '../types/models';
import { COMMON_GAMES } from '../types/models';
import { money, signedMoney, duration, netColor } from '../lib/format';

function Stat({ label, value, color }: { label: string; value: string; color?: string }) {
  return (
    <Box>
      <Typography variant="caption" color="text.secondary">{label}</Typography>
      <Typography variant="h6" sx={{ color: color ?? 'text.primary' }}>{value}</Typography>
    </Box>
  );
}

export function SessionDetailPage() {
  const { id = '' } = useParams();
  const nav = useNavigate();
  const [data, setData] = useState<SessionDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // add-event form
  const [game, setGame] = useState<string>('Roulette');
  const [amount, setAmount] = useState('');
  const [points, setPoints] = useState('');
  const [outcome, setOutcome] = useState<'win' | 'loss'>('win');
  const [busy, setBusy] = useState(false);

  // close dialog
  const [closeOpen, setCloseOpen] = useState(false);
  const [cashOut, setCashOut] = useState('');

  const load = useCallback(() => {
    setLoading(true);
    getSession(id)
      .then(setData)
      .catch(e => setError(e?.response?.status === 404 ? 'Session not found.' : (e?.message ?? 'Failed to load.')))
      .finally(() => setLoading(false));
  }, [id]);
  useEffect(load, [load]);

  async function submitEvent() {
    const a = Number(amount);
    if (!game.trim()) return;
    if (!Number.isFinite(a) || a <= 0) { setError('Enter a positive amount.'); return; }
    setBusy(true);
    setError(null);
    try {
      await addEvent(id, {
        game,
        amount: outcome === 'loss' ? -Math.abs(a) : Math.abs(a),
        points: Number(points) || 0,
      });
      setAmount(''); setPoints('');
      load();
    } catch (e: any) {
      setError(e?.response?.data?.error ?? e?.message ?? 'Failed to add event.');
    } finally {
      setBusy(false);
    }
  }

  async function submitClose() {
    const c = Number(cashOut);
    if (!Number.isFinite(c) || c < 0) { setError('Cash-out must be zero or positive.'); return; }
    setBusy(true);
    try {
      await closeSession(id, { cashOut: c });
      setCloseOpen(false);
      load();
    } catch (e: any) {
      setError(e?.response?.data?.error ?? e?.message ?? 'Failed to close session.');
    } finally {
      setBusy(false);
    }
  }

  async function removeEvent(eventId: string) {
    await deleteEvent(id, eventId);
    load();
  }

  async function removeSession() {
    await deleteSession(id);
    nav('/casino/sessions');
  }

  if (loading) return <Box sx={{ display: 'flex', justifyContent: 'center', py: 8 }}><CircularProgress /></Box>;
  if (error && !data) return <Alert severity="error">{error}</Alert>;
  if (!data) return null;

  const s = data.session;
  const isOpen = s.status === 'Open';

  return (
    <Stack spacing={3}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 2 }}>
        <Box>
          <Button size="small" component={RouterLink} to="/casino/sessions">&larr; Sessions</Button>
          <Typography variant="h4" sx={{ mt: 1 }}>
            {s.casinoName} <Chip size="small" label={s.status} color={isOpen ? 'primary' : 'default'} sx={{ ml: 1, verticalAlign: 'middle' }} />
          </Typography>
        </Box>
        <Stack direction="row" spacing={1}>
          {isOpen && <Button variant="outlined" component={RouterLink} to="/casino/table">Table Mode</Button>}
          {isOpen && <Button variant="contained" onClick={() => setCloseOpen(true)}>Cash out &amp; close</Button>}
          <Button color="error" onClick={removeSession}>Delete</Button>
        </Stack>
      </Box>

      {error && <Alert severity="error" onClose={() => setError(null)}>{error}</Alert>}

      <Paper sx={{ p: 2 }}>
        <Grid container spacing={2}>
          <Grid size={{ xs: 6, md: 2 }}><Stat label="Buy-in" value={money(s.buyIn)} /></Grid>
          <Grid size={{ xs: 6, md: 2 }}><Stat label="Cash-out" value={s.cashOut == null ? '—' : money(s.cashOut)} /></Grid>
          <Grid size={{ xs: 6, md: 2 }}><Stat label="Net" value={signedMoney(s.net)} color={netColor(s.net)} /></Grid>
          <Grid size={{ xs: 6, md: 2 }}><Stat label="Time" value={duration(s.durationMinutes)} /></Grid>
          <Grid size={{ xs: 6, md: 2 }}><Stat label="Points" value={`${s.pointsEarned}`} /></Grid>
          <Grid size={{ xs: 6, md: 2 }}><Stat label="Game" value={s.primaryGame ?? '—'} /></Grid>
        </Grid>
      </Paper>

      {isOpen && (
        <Paper sx={{ p: 2 }}>
          <Typography variant="h6" gutterBottom>Log an outcome</Typography>
          <Grid container spacing={2} alignItems="center">
            <Grid size={{ xs: 12, sm: 4 }}>
              <TextField label="Game" value={game} onChange={e => setGame(e.target.value)} select fullWidth size="small">
                {COMMON_GAMES.map(g => <MenuItem key={g} value={g}>{g}</MenuItem>)}
              </TextField>
            </Grid>
            <Grid size={{ xs: 12, sm: 3 }}>
              <ToggleButtonGroup exclusive value={outcome} onChange={(_, v) => v && setOutcome(v)} size="small" fullWidth>
                <ToggleButton value="win" color="success">Win</ToggleButton>
                <ToggleButton value="loss" color="error">Loss</ToggleButton>
              </ToggleButtonGroup>
            </Grid>
            <Grid size={{ xs: 6, sm: 2 }}>
              <TextField label="Amount" value={amount} onChange={e => setAmount(e.target.value)} type="number" size="small" fullWidth />
            </Grid>
            <Grid size={{ xs: 6, sm: 2 }}>
              <TextField label="Points" value={points} onChange={e => setPoints(e.target.value)} type="number" size="small" fullWidth />
            </Grid>
            <Grid size={{ xs: 12, sm: 1 }}>
              <Button variant="contained" onClick={submitEvent} disabled={busy} fullWidth>Add</Button>
            </Grid>
          </Grid>
        </Paper>
      )}

      <Paper sx={{ p: 2 }}>
        <Typography variant="h6" gutterBottom>Timeline ({data.events.length})</Typography>
        <Divider />
        {data.events.length === 0 ? (
          <Typography color="text.secondary" sx={{ py: 2 }}>No outcomes logged yet.</Typography>
        ) : (
          <List dense>
            {data.events.map(ev => (
              <ListItem key={ev.id}
                secondaryAction={isOpen && (
                  <IconButton edge="end" size="small" onClick={() => removeEvent(ev.id)}>
                    <DeleteOutlineIcon fontSize="small" />
                  </IconButton>
                )}>
                <ListItemText
                  primary={
                    <Box component="span" sx={{ color: netColor(ev.amount), fontWeight: 600 }}>
                      {signedMoney(ev.amount)} <Box component="span" sx={{ color: 'text.primary', fontWeight: 400 }}>· {ev.game}</Box>
                    </Box>
                  }
                  secondary={`${new Date(ev.at).toLocaleString()}${ev.points ? ` · +${ev.points} pts` : ''}${ev.note ? ` · ${ev.note}` : ''}`}
                />
              </ListItem>
            ))}
          </List>
        )}
      </Paper>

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
