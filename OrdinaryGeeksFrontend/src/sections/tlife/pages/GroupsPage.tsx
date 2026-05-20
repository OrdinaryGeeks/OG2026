import {
  Alert, Box, Button, Card, CardActionArea, CardContent, Chip,
  CircularProgress, Dialog, DialogActions, DialogContent, DialogTitle,
  Grid2 as Grid, MenuItem, Stack, Tab, Tabs, TextField, Typography,
} from '@mui/material';
import { Add, Groups as GroupsIcon, Lock, LockOpen } from '@mui/icons-material';
import { useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { GroupPrivacy, GroupSummary } from '../types';

const PRIVACY_LABEL: Record<GroupPrivacy, string> = {
  open: 'Open',
  request: 'Request to join',
  secret: 'Secret',
};

const FOCUS_OPTIONS = ['', 'weight-loss', 'strength', 'mental-health',
  'nutrition', 'general'];

export function GroupsPage() {
  const nav = useNavigate();
  const [tab, setTab] = useState<'discover' | 'mine'>('discover');
  const [groups, setGroups] = useState<GroupSummary[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [focus, setFocus] = useState('');
  const [createOpen, setCreateOpen] = useState(false);

  useEffect(() => {
    let alive = true;
    setLoading(true); setError(null);
    api.listGroups({
      mine: tab === 'mine',
      focus: focus || undefined,
    })
      .then(rows => { if (alive) setGroups(rows); })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [tab, focus]);

  const filtered = useMemo(() => {
    const q = search.toLowerCase().trim();
    if (!q) return groups;
    return groups.filter(g =>
      g.name.toLowerCase().includes(q) ||
      g.description.toLowerCase().includes(q));
  }, [groups, search]);

  return (
    <Stack spacing={3}>
      <Box display="flex" alignItems="center" justifyContent="space-between">
        <Box>
          <Typography variant="h4" fontWeight={700}>Accountability Groups</Typography>
          <Typography color="text.secondary">
            Join groups to share your journey, encourage each other, and stay
            consistent. Post updates, drop quick chats, hold each other accountable.
          </Typography>
        </Box>
        <Button variant="contained" startIcon={<Add />}
          onClick={() => setCreateOpen(true)}>
          New group
        </Button>
      </Box>

      <Tabs value={tab} onChange={(_, v) => setTab(v)}>
        <Tab value="discover" label="Discover" />
        <Tab value="mine" label="My groups" />
      </Tabs>

      <Stack direction="row" spacing={2}>
        <TextField
          label="Search"
          size="small"
          value={search}
          onChange={e => setSearch(e.target.value)}
          sx={{ minWidth: 240 }}
        />
        <TextField
          label="Focus"
          size="small"
          select
          value={focus}
          onChange={e => setFocus(e.target.value)}
          sx={{ minWidth: 200 }}
        >
          {FOCUS_OPTIONS.map(f => (
            <MenuItem key={f} value={f}>{f || 'All'}</MenuItem>
          ))}
        </TextField>
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}

      {loading ? (
        <Box display="flex" justifyContent="center" py={6}>
          <CircularProgress />
        </Box>
      ) : filtered.length === 0 ? (
        <Card variant="outlined">
          <CardContent>
            <Typography color="text.secondary">
              {tab === 'mine'
                ? "You haven't joined any groups yet. Hop over to Discover."
                : 'No groups match your filters. Be the first to start one.'}
            </Typography>
          </CardContent>
        </Card>
      ) : (
        <Grid container spacing={2}>
          {filtered.map(g => (
            <Grid key={g.id} size={{ xs: 12, sm: 6, md: 4 }}>
              <Card variant="outlined">
                <CardActionArea onClick={() => nav(`/tlife/groups/${g.id}`)}>
                  <CardContent>
                    <Box display="flex" alignItems="center" gap={1} mb={1}>
                      <GroupsIcon color="primary" fontSize="small" />
                      <Typography variant="h6" sx={{ flexGrow: 1 }}>{g.name}</Typography>
                      {g.privacy === 'open'
                        ? <LockOpen fontSize="small" color="action" />
                        : <Lock fontSize="small" color="action" />}
                    </Box>
                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{
                        display: '-webkit-box',
                        WebkitLineClamp: 3,
                        WebkitBoxOrient: 'vertical',
                        overflow: 'hidden',
                        minHeight: 60,
                      }}
                    >
                      {g.description || 'No description.'}
                    </Typography>
                    <Stack direction="row" spacing={1} mt={2} flexWrap="wrap">
                      <Chip size="small" label={PRIVACY_LABEL[g.privacy]} />
                      {g.focus && <Chip size="small" label={g.focus} variant="outlined" />}
                      <Chip size="small" label={`${g.memberCount} member${g.memberCount === 1 ? '' : 's'}`} variant="outlined" />
                      {g.myRole && (
                        <Chip size="small" color="success"
                          label={g.myRole === 'owner' ? 'You own this' : 'Joined'} />
                      )}
                    </Stack>
                  </CardContent>
                </CardActionArea>
              </Card>
            </Grid>
          ))}
        </Grid>
      )}

      <CreateGroupDialog
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        onCreated={(g) => {
          setCreateOpen(false);
          nav(`/tlife/groups/${g.id}`);
        }}
      />
    </Stack>
  );
}

function CreateGroupDialog(props: {
  open: boolean;
  onClose: () => void;
  onCreated: (g: { id: string }) => void;
}) {
  const { open, onClose, onCreated } = props;
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [privacy, setPrivacy] = useState<GroupPrivacy>('open');
  const [focus, setFocus] = useState('weight-loss');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (open) {
      setName(''); setDescription(''); setPrivacy('open');
      setFocus('weight-loss'); setBusy(false); setError(null);
    }
  }, [open]);

  async function save() {
    if (!name.trim()) { setError('Name is required.'); return; }
    setBusy(true); setError(null);
    try {
      const g = await api.createGroup({
        name: name.trim(),
        description: description.trim(),
        privacy,
        focus,
      });
      onCreated(g);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Start a group</DialogTitle>
      <DialogContent>
        <Stack spacing={2} mt={1}>
          {error && <Alert severity="error">{error}</Alert>}
          <TextField
            label="Group name" value={name}
            onChange={e => setName(e.target.value)}
            inputProps={{ maxLength: 120 }} autoFocus />
          <TextField
            label="Description" multiline minRows={3}
            value={description} onChange={e => setDescription(e.target.value)}
            inputProps={{ maxLength: 2000 }} />
          <TextField select label="Privacy" value={privacy}
            onChange={e => setPrivacy(e.target.value as GroupPrivacy)}>
            <MenuItem value="open">Open — anyone can join</MenuItem>
            <MenuItem value="request">Request to join — owner approves</MenuItem>
            <MenuItem value="secret">Secret — invite only, hidden from search</MenuItem>
          </TextField>
          <TextField select label="Focus" value={focus}
            onChange={e => setFocus(e.target.value)}>
            {FOCUS_OPTIONS.filter(Boolean).map(f =>
              <MenuItem key={f} value={f}>{f}</MenuItem>)}
          </TextField>
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={busy}>Cancel</Button>
        <Button onClick={save} variant="contained" disabled={busy}>
          {busy ? 'Creating…' : 'Create'}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
