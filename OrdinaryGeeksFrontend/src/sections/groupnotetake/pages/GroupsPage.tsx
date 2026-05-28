import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Card, CardActions, CardContent, Chip, Dialog,
  DialogActions, DialogContent, DialogTitle, Stack, TextField, Typography,
} from '@mui/material';
import { groupsApi } from '../api/client';
import { useGroupStore } from '../store/groupStore';

export function GroupsPage() {
  const { groups, refresh, add, remove, setActive, activeGroupId } = useGroupStore();
  const [createOpen, setCreateOpen] = useState(false);
  const [joinOpen, setJoinOpen] = useState(false);
  const [name, setName] = useState('');
  const [joinCode, setJoinCode] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => { void refresh(); }, [refresh]);

  async function handleCreate() {
    setBusy(true); setError(null);
    try {
      const g = await groupsApi.create(name.trim());
      add(g);
      setCreateOpen(false); setName('');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : String(err));
    } finally { setBusy(false); }
  }

  async function handleJoin() {
    setBusy(true); setError(null);
    try {
      const g = await groupsApi.join(joinCode.trim().toUpperCase());
      // refresh from server so memberCount + role are accurate
      add(g);
      setJoinOpen(false); setJoinCode('');
      void refresh();
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : String(err));
    } finally { setBusy(false); }
  }

  async function handleLeave(id: string) {
    if (!window.confirm('Leave this group?')) return;
    await groupsApi.leave(id);
    remove(id);
  }

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this group for everyone? This cannot be undone.')) return;
    await groupsApi.remove(id);
    remove(id);
  }

  return (
    <Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
        <Typography variant="h6">Your Groups</Typography>
        <Stack direction="row" spacing={1}>
          <Button variant="outlined" onClick={() => setJoinOpen(true)}>Join by code</Button>
          <Button variant="contained" onClick={() => setCreateOpen(true)}>Create group</Button>
        </Stack>
      </Stack>

      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      <Stack spacing={2}>
        {groups.length === 0 && (
          <Typography color="text.secondary">No groups yet. Create one above, or ask a friend for a join code.</Typography>
        )}
        {groups.map((g) => (
          <Card key={g.id} variant="outlined">
            <CardContent>
              <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                <Typography variant="h6">{g.name}</Typography>
                <Chip size="small" label={g.role} color={g.role === 'owner' ? 'primary' : 'default'} />
                {activeGroupId === g.id && <Chip size="small" label="active" color="success" />}
              </Stack>
              <Typography variant="body2" color="text.secondary">
                Join code: <strong>{g.joinCode}</strong> · {g.memberCount} member{g.memberCount === 1 ? '' : 's'}
              </Typography>
            </CardContent>
            <CardActions>
              <Button size="small" onClick={() => setActive(g.id)} disabled={activeGroupId === g.id}>
                Set active
              </Button>
              {g.role === 'owner'
                ? <Button size="small" color="error" onClick={() => handleDelete(g.id)}>Delete</Button>
                : <Button size="small" color="warning" onClick={() => handleLeave(g.id)}>Leave</Button>}
            </CardActions>
          </Card>
        ))}
      </Stack>

      <Dialog open={createOpen} onClose={() => setCreateOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>New group</DialogTitle>
        <DialogContent>
          <TextField
            autoFocus margin="normal" label="Group name" fullWidth
            value={name} onChange={(e) => setName(e.target.value)}
            placeholder="e.g. BIO-201 Spring '26"
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCreateOpen(false)}>Cancel</Button>
          <Button variant="contained" disabled={busy || !name.trim()} onClick={handleCreate}>Create</Button>
        </DialogActions>
      </Dialog>

      <Dialog open={joinOpen} onClose={() => setJoinOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>Join a group</DialogTitle>
        <DialogContent>
          <TextField
            autoFocus margin="normal" label="Join code" fullWidth
            value={joinCode}
            onChange={(e) => setJoinCode(e.target.value.toUpperCase())}
            inputProps={{ maxLength: 16, style: { letterSpacing: 2, fontFamily: 'monospace' } }}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setJoinOpen(false)}>Cancel</Button>
          <Button variant="contained" disabled={busy || !joinCode.trim()} onClick={handleJoin}>Join</Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}
