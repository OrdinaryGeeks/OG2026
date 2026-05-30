import { useEffect, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import {
  Alert, Button, Chip, CircularProgress, Divider, MenuItem, Select, Stack,
  TextField, Typography,
} from '@mui/material';
import {
  goalsApi, type Friend, type Goal, type GoalUpdate, type Participant,
} from '../api';
import { PostCard } from '../components/PostCard';

export function GoalDetailPage() {
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const [goal, setGoal] = useState<Goal | null>(null);
  const [participants, setParticipants] = useState<Participant[]>([]);
  const [updates, setUpdates] = useState<GoalUpdate[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  async function load() {
    setLoading(true);
    setError(null);
    try {
      const [g, p, u] = await Promise.all([
        goalsApi.getGoal(id),
        goalsApi.participants(id),
        goalsApi.listUpdates(id),
      ]);
      setGoal(g);
      setParticipants(p);
      setUpdates(u);
    } catch {
      setError('Could not load this goal.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { void load(); }, [id]);

  if (loading) return <CircularProgress />;
  if (error || !goal) return <Alert severity="error">{error ?? 'Goal not found.'}</Alert>;

  const isOwner = goal.callerRole === 'owner';

  async function complete() {
    await goalsApi.completeGoal(id);
    await load();
  }
  async function remove() {
    if (!confirm('Delete this goal and all its posts?')) return;
    await goalsApi.deleteGoal(id);
    navigate('/goals/goals');
  }
  async function leave() {
    await goalsApi.leaveGoal(id);
    navigate('/goals/goals');
  }

  return (
    <Stack spacing={2}>
      <Stack direction="row" justifyContent="space-between" alignItems="flex-start">
        <div>
          <Typography variant="h5">{goal.title}</Typography>
          {goal.description && <Typography color="text.secondary">{goal.description}</Typography>}
          <Stack direction="row" spacing={1} mt={1}>
            <Chip size="small" label={goal.status} color={goal.status === 'completed' ? 'success' : 'default'} />
            {goal.isGroup && <Chip size="small" label={`${goal.participantCount} members`} />}
            <Chip size="small" variant="outlined" label={goal.visibility} />
          </Stack>
        </div>
        <Stack direction="row" spacing={1}>
          {isOwner && goal.status !== 'completed' && <Button onClick={() => void complete()}>Mark done</Button>}
          {isOwner ? (
            <Button color="error" onClick={() => void remove()}>Delete</Button>
          ) : (
            <Button color="error" onClick={() => void leave()}>Leave</Button>
          )}
        </Stack>
      </Stack>

      {goal.isGroup && (
        <GroupTools goal={goal} participants={participants} onChanged={load} />
      )}

      <Divider />
      <NewUpdate goalId={id} onPosted={load} />

      <Divider textAlign="left"><Typography variant="overline">Posts</Typography></Divider>
      {updates.length === 0
        ? <Typography color="text.secondary">No posts yet. Share your first update above.</Typography>
        : updates.map((u) => <PostCard key={u.id} update={u} showGoal={false} />)}
    </Stack>
  );
}

function GroupTools({ goal, participants, onChanged }: {
  goal: Goal; participants: Participant[]; onChanged: () => Promise<void>;
}) {
  const [friends, setFriends] = useState<Friend[]>([]);
  const [pick, setPick] = useState('');
  const [code, setCode] = useState(goal.inviteCode ?? '');
  const isOwner = goal.callerRole === 'owner';

  useEffect(() => { goalsApi.listFriends().then(setFriends).catch(() => undefined); }, []);

  const memberIds = new Set(participants.map((p) => p.userId));
  const invitable = friends.filter((f) => !memberIds.has(f.userId));

  async function invite() {
    if (!pick) return;
    await goalsApi.inviteFriend(goal.id, pick);
    setPick('');
    await onChanged();
  }
  async function rotate() {
    const g = await goalsApi.rotateInvite(goal.id);
    setCode(g.inviteCode ?? '');
  }

  return (
    <Stack spacing={1}>
      <Stack direction="row" spacing={1} alignItems="center">
        <Typography variant="body2">Invite a friend:</Typography>
        <Select size="small" value={pick} displayEmpty onChange={(e) => setPick(e.target.value)} sx={{ minWidth: 180 }}>
          <MenuItem value=""><em>Choose…</em></MenuItem>
          {invitable.map((f) => (
            <MenuItem key={f.userId} value={f.userId}>{f.displayName ?? f.email}</MenuItem>
          ))}
        </Select>
        <Button size="small" onClick={() => void invite()} disabled={!pick}>Invite</Button>
      </Stack>
      {code && (
        <Stack direction="row" spacing={1} alignItems="center">
          <Typography variant="body2">Invite code:</Typography>
          <Chip label={code} onClick={() => navigator.clipboard?.writeText(code)} />
          {isOwner && <Button size="small" onClick={() => void rotate()}>Rotate</Button>}
        </Stack>
      )}
      <Stack direction="row" spacing={1} flexWrap="wrap">
        {participants.map((p) => (
          <Chip key={p.id} size="small" variant="outlined"
            label={`${p.displayName ?? p.userId.slice(0, 6)}${p.role === 'owner' ? ' (owner)' : ''}`} />
        ))}
      </Stack>
    </Stack>
  );
}

function NewUpdate({ goalId, onPosted }: { goalId: string; onPosted: () => Promise<void> }) {
  const [body, setBody] = useState('');
  const [files, setFiles] = useState<File[]>([]);
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);
  const fileRef = useRef<HTMLInputElement>(null);

  async function post() {
    if (!body.trim()) { setErr('Write something first.'); return; }
    setBusy(true);
    setErr(null);
    try {
      const update = await goalsApi.createUpdate(goalId, body.trim());
      for (const f of files) await goalsApi.uploadPhoto(update.id, f);
      setBody('');
      setFiles([]);
      if (fileRef.current) fileRef.current.value = '';
      await onPosted();
    } catch {
      setErr('Could not post your update.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <Stack spacing={1}>
      {err && <Alert severity="error">{err}</Alert>}
      <TextField
        placeholder="Share an update on this goal…" value={body} multiline minRows={2}
        onChange={(e) => setBody(e.target.value)}
      />
      <Stack direction="row" spacing={1} alignItems="center">
        <Button component="label" size="small" variant="outlined">
          Add photos
          <input
            ref={fileRef} hidden type="file" accept="image/*" multiple
            onChange={(e) => setFiles(Array.from(e.target.files ?? []))}
          />
        </Button>
        {files.length > 0 && <Typography variant="body2">{files.length} selected</Typography>}
        <Button variant="contained" onClick={() => void post()} disabled={busy} sx={{ ml: 'auto' }}>Post</Button>
      </Stack>
    </Stack>
  );
}
