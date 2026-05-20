import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Alert, Box, Button, Card, CardActions, CardContent, Chip, Dialog, DialogActions,
  DialogContent, DialogTitle, FormControl, FormControlLabel, MenuItem,
  Radio, RadioGroup, Stack, TextField, Typography,
} from '@mui/material';
import { cvApi, type Group } from '../api';

export function GroupsPage() {
  const [groups, setGroups] = useState<Group[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [filter, setFilter] = useState<'all' | 'mine'>('all');
  const [createOpen, setCreateOpen] = useState(false);
  const [joinOpen, setJoinOpen] = useState(false);

  async function refresh(scope: 'all' | 'mine') {
    setLoading(true);
    try {
      const rows = await cvApi.listGroups(scope === 'mine');
      setGroups(rows);
      setError(null);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to load groups.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { refresh(filter); }, [filter]);

  return (
    <Box>
      <Stack direction="row" alignItems="center" gap={2} mb={2}>
        <Typography variant="h5" sx={{ flexGrow: 1 }}>Groups</Typography>
        <TextField
          select size="small" value={filter}
          onChange={(e) => setFilter(e.target.value as 'all' | 'mine')}
        >
          <MenuItem value="all">All visible</MenuItem>
          <MenuItem value="mine">My groups</MenuItem>
        </TextField>
        <Button variant="outlined" onClick={() => setJoinOpen(true)}>Join by code</Button>
        <Button variant="contained" onClick={() => setCreateOpen(true)}>New group</Button>
      </Stack>
      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
      {loading ? (
        <Typography color="text.secondary">Loading…</Typography>
      ) : groups.length === 0 ? (
        <Typography color="text.secondary">
          No groups yet. Create one or join with an invite code.
        </Typography>
      ) : (
        <Stack gap={2}>
          {groups.map((g) => <GroupCard key={g.id} group={g} onChange={() => refresh(filter)} />)}
        </Stack>
      )}
      <CreateGroupDialog open={createOpen} onClose={() => setCreateOpen(false)} onCreated={() => refresh(filter)} />
      <JoinGroupDialog open={joinOpen} onClose={() => setJoinOpen(false)} onJoined={() => refresh(filter)} />
    </Box>
  );
}

function GroupCard({ group, onChange }: { group: Group; onChange: () => void }) {
  const [busy, setBusy] = useState(false);
  const isMember = !!group.callerRole;
  async function joinPublic() {
    setBusy(true);
    try { await cvApi.joinPublic(group.id); onChange(); }
    finally { setBusy(false); }
  }
  return (
    <Card>
      <CardContent>
        <Stack direction="row" gap={1} alignItems="center" mb={1}>
          <Typography variant="h6">{group.name}</Typography>
          <Chip size="small" label={group.visibility} color={group.visibility === 'public' ? 'success' : 'default'} />
          {group.callerRole && (
            <Chip size="small" label={group.callerRole} color={group.callerRole === 'admin' ? 'primary' : 'default'} />
          )}
        </Stack>
        <Typography variant="body2" color="text.secondary">{group.description || 'No description.'}</Typography>
        <Typography variant="caption" color="text.secondary">
          {group.memberCount} member{group.memberCount === 1 ? '' : 's'}
        </Typography>
      </CardContent>
      <CardActions>
        {isMember ? (
          <Button component={Link} to={`../groups/${group.id}`} size="small">Open</Button>
        ) : group.visibility === 'public' ? (
          <Button size="small" disabled={busy} onClick={joinPublic}>Join</Button>
        ) : (
          <Typography variant="caption" color="text.secondary" sx={{ px: 1 }}>
            Private. Ask an admin for an invite code.
          </Typography>
        )}
      </CardActions>
    </Card>
  );
}

function CreateGroupDialog(props: { open: boolean; onClose: () => void; onCreated: () => void }) {
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [visibility, setVisibility] = useState<'public' | 'private'>('private');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  async function submit() {
    setBusy(true);
    try {
      await cvApi.createGroup({ name, description, visibility });
      setName(''); setDescription(''); setVisibility('private');
      props.onCreated();
      props.onClose();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to create group.');
    } finally {
      setBusy(false);
    }
  }
  return (
    <Dialog open={props.open} onClose={props.onClose} fullWidth maxWidth="sm">
      <DialogTitle>New group</DialogTitle>
      <DialogContent>
        <Stack gap={2} mt={1}>
          {error && <Alert severity="error">{error}</Alert>}
          <TextField label="Name" value={name} onChange={(e) => setName(e.target.value)} fullWidth />
          <TextField
            label="Description" value={description}
            onChange={(e) => setDescription(e.target.value)}
            fullWidth multiline minRows={3}
          />
          <FormControl>
            <RadioGroup row value={visibility} onChange={(e) => setVisibility(e.target.value as 'public' | 'private')}>
              <FormControlLabel value="private" control={<Radio />} label="Private (invite only)" />
              <FormControlLabel value="public" control={<Radio />} label="Public (discoverable)" />
            </RadioGroup>
          </FormControl>
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        <Button variant="contained" onClick={submit} disabled={busy || !name.trim()}>Create</Button>
      </DialogActions>
    </Dialog>
  );
}

function JoinGroupDialog(props: { open: boolean; onClose: () => void; onJoined: () => void }) {
  const [code, setCode] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  async function submit() {
    setBusy(true);
    try {
      await cvApi.joinByCode(code.trim());
      setCode('');
      props.onJoined();
      props.onClose();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Invite code not recognized.');
    } finally {
      setBusy(false);
    }
  }
  return (
    <Dialog open={props.open} onClose={props.onClose} fullWidth maxWidth="xs">
      <DialogTitle>Join with invite code</DialogTitle>
      <DialogContent>
        <Stack gap={2} mt={1}>
          {error && <Alert severity="error">{error}</Alert>}
          <TextField label="Invite code" value={code} onChange={(e) => setCode(e.target.value)} fullWidth autoFocus />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        <Button variant="contained" onClick={submit} disabled={busy || !code.trim()}>Join</Button>
      </DialogActions>
    </Dialog>
  );
}
