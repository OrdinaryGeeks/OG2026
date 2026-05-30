import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Alert, Button, Card, CardActionArea, CardContent, Checkbox, Chip, CircularProgress,
  Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, MenuItem, Stack,
  TextField, Typography,
} from '@mui/material';
import { goalsApi, type CreateGoalBody, type Goal, type Visibility } from '../api';

export function MyGoalsPage() {
  const [goals, setGoals] = useState<Goal[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [createOpen, setCreateOpen] = useState(false);
  const [joinCode, setJoinCode] = useState('');

  async function load() {
    setLoading(true);
    setError(null);
    try {
      setGoals(await goalsApi.listGoals());
    } catch {
      setError('Could not load your goals.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { void load(); }, []);

  async function join() {
    if (!joinCode.trim()) return;
    try {
      await goalsApi.joinByCode(joinCode.trim());
      setJoinCode('');
      await load();
    } catch {
      setError('That invite code was not recognized.');
    }
  }

  return (
    <Stack spacing={2}>
      <Stack direction="row" justifyContent="space-between" alignItems="center">
        <Typography variant="h5">My Goals</Typography>
        <Button variant="contained" onClick={() => setCreateOpen(true)}>New goal</Button>
      </Stack>

      <Stack direction="row" spacing={1}>
        <TextField
          size="small" label="Join a group goal by code" value={joinCode}
          onChange={(e) => setJoinCode(e.target.value)} sx={{ flexGrow: 1 }}
        />
        <Button onClick={() => void join()}>Join</Button>
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}
      {loading ? <CircularProgress /> : goals.length === 0 ? (
        <Typography color="text.secondary">No goals yet. Start one to begin tracking.</Typography>
      ) : (
        goals.map((g) => (
          <Card key={g.id} variant="outlined">
            <CardActionArea component={Link} to={`/goals/goals/${g.id}`}>
              <CardContent>
                <Stack direction="row" justifyContent="space-between" alignItems="center">
                  <Typography variant="h6">{g.title}</Typography>
                  <Stack direction="row" spacing={1}>
                    {g.isGroup && <Chip size="small" label={`${g.participantCount} members`} />}
                    <Chip
                      size="small"
                      color={g.status === 'completed' ? 'success' : 'default'}
                      label={g.status}
                    />
                  </Stack>
                </Stack>
                {g.description && (
                  <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
                    {g.description}
                  </Typography>
                )}
              </CardContent>
            </CardActionArea>
          </Card>
        ))
      )}

      <CreateGoalDialog
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        onCreated={() => { setCreateOpen(false); void load(); }}
      />
    </Stack>
  );
}

function CreateGoalDialog({ open, onClose, onCreated }: {
  open: boolean; onClose: () => void; onCreated: () => void;
}) {
  const [form, setForm] = useState<CreateGoalBody>({
    title: '', description: '', category: '', isGroup: false, visibility: 'friends',
  });
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);

  function set<K extends keyof CreateGoalBody>(k: K, v: CreateGoalBody[K]) {
    setForm((f) => ({ ...f, [k]: v }));
  }

  async function submit() {
    if (!form.title.trim()) { setErr('Title is required.'); return; }
    setBusy(true);
    setErr(null);
    try {
      await goalsApi.createGoal({ ...form, title: form.title.trim() });
      setForm({ title: '', description: '', category: '', isGroup: false, visibility: 'friends' });
      onCreated();
    } catch {
      setErr('Could not create the goal.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <Dialog open={open} onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>New goal</DialogTitle>
      <DialogContent>
        <Stack spacing={2} mt={1}>
          {err && <Alert severity="error">{err}</Alert>}
          <TextField label="Title" value={form.title} onChange={(e) => set('title', e.target.value)} required />
          <TextField
            label="Description" value={form.description} multiline minRows={2}
            onChange={(e) => set('description', e.target.value)}
          />
          <TextField label="Category" value={form.category} onChange={(e) => set('category', e.target.value)} />
          <TextField
            select label="Visibility" value={form.visibility}
            onChange={(e) => set('visibility', e.target.value as Visibility)}
          >
            <MenuItem value="friends">Friends can see posts</MenuItem>
            <MenuItem value="private">Private (only participants)</MenuItem>
          </TextField>
          <FormControlLabel
            control={<Checkbox checked={form.isGroup} onChange={(e) => set('isGroup', e.target.checked)} />}
            label="Group goal (friends can join via invite code)"
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" onClick={() => void submit()} disabled={busy}>Create</Button>
      </DialogActions>
    </Dialog>
  );
}
