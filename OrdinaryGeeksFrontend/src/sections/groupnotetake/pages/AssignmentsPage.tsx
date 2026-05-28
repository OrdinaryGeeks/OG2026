import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Card, CardContent, Chip, Dialog,
  DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField, Typography,
} from '@mui/material';
import { assignmentUpdatesApi } from '../api/client';
import { useGroupStore } from '../store/groupStore';
import { GroupPicker } from '../components/GroupPicker';
import type { AssignmentUpdate, AssignmentChangeType } from '../types';

const changeTypeLabel: Record<AssignmentChangeType, string> = {
  due_date: 'Due date changed',
  scope: 'Scope changed',
  other: 'Update',
};

const changeTypeColor: Record<AssignmentChangeType, 'primary' | 'warning' | 'default'> = {
  due_date: 'warning',
  scope: 'primary',
  other: 'default',
};

export function AssignmentsPage() {
  const groupId = useGroupStore((s) => s.activeGroupId);
  const [updates, setUpdates] = useState<AssignmentUpdate[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [open, setOpen] = useState(false);
  const [className, setClassName] = useState('');
  const [assignmentName, setAssignmentName] = useState('');
  const [changeType, setChangeType] = useState<AssignmentChangeType>('due_date');
  const [description, setDescription] = useState('');
  const [newDueDate, setNewDueDate] = useState('');

  useEffect(() => {
    if (!groupId) { setUpdates([]); return; }
    let cancelled = false;
    setLoading(true); setError(null);
    assignmentUpdatesApi.list(groupId)
      .then((rows) => { if (!cancelled) setUpdates(rows); })
      .catch((err) => { if (!cancelled) setError(err instanceof Error ? err.message : String(err)); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [groupId]);

  async function handlePost() {
    if (!groupId) return;
    const payload = {
      className: className.trim(),
      assignmentName: assignmentName.trim(),
      changeType,
      description: description.trim(),
      newDueDate: changeType === 'due_date' && newDueDate ? new Date(newDueDate).toISOString() : null,
    };
    const u = await assignmentUpdatesApi.create(groupId, payload);
    setUpdates((rows) => [u, ...rows]);
    setOpen(false);
    setClassName(''); setAssignmentName(''); setDescription(''); setNewDueDate(''); setChangeType('due_date');
  }

  return (
    <Box>
      <Typography variant="h6">Assignment Updates</Typography>
      <Typography variant="body2" color="text.secondary">
        Missed class? Catch up on what changed about open assignments.
      </Typography>
      <GroupPicker />
      {!groupId ? null : (
        <Stack spacing={2}>
          <Stack direction="row" justifyContent="flex-end">
            <Button variant="contained" onClick={() => setOpen(true)}>Post update</Button>
          </Stack>
          {error && <Alert severity="error">{error}</Alert>}
          {loading && <Typography color="text.secondary">Loading…</Typography>}
          {!loading && updates.length === 0 && <Typography color="text.secondary">No assignment updates yet.</Typography>}
          {updates.map((u) => (
            <Card key={u.id} variant="outlined">
              <CardContent>
                <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
                  <Chip size="small" label={u.className} />
                  <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>{u.assignmentName}</Typography>
                  <Chip
                    size="small" color={changeTypeColor[u.changeType]}
                    label={changeTypeLabel[u.changeType]}
                  />
                </Stack>
                {u.changeType === 'due_date' && u.newDueDate && (
                  <Typography variant="body2" sx={{ mt: 0.5 }}>
                    <strong>New due date:</strong> {new Date(u.newDueDate).toLocaleString()}
                  </Typography>
                )}
                {u.description && (
                  <Typography variant="body2" sx={{ mt: 1, whiteSpace: 'pre-wrap' }}>{u.description}</Typography>
                )}
                <Typography variant="caption" color="text.secondary">
                  {u.authorDisplayName} · {new Date(u.createdAt).toLocaleString()}
                </Typography>
              </CardContent>
            </Card>
          ))}
        </Stack>
      )}

      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>Post an assignment update</DialogTitle>
        <DialogContent>
          <TextField
            margin="normal" label="Class" fullWidth required autoFocus
            value={className} onChange={(e) => setClassName(e.target.value)}
          />
          <TextField
            margin="normal" label="Assignment" fullWidth required
            value={assignmentName} onChange={(e) => setAssignmentName(e.target.value)}
          />
          <TextField
            margin="normal" label="Change type" select fullWidth
            value={changeType} onChange={(e) => setChangeType(e.target.value as AssignmentChangeType)}
          >
            <MenuItem value="due_date">Due date changed</MenuItem>
            <MenuItem value="scope">Scope changed</MenuItem>
            <MenuItem value="other">Other update</MenuItem>
          </TextField>
          {changeType === 'due_date' && (
            <TextField
              margin="normal" label="New due date" type="datetime-local" fullWidth
              InputLabelProps={{ shrink: true }}
              value={newDueDate} onChange={(e) => setNewDueDate(e.target.value)}
            />
          )}
          <TextField
            margin="normal" label="Description" fullWidth multiline minRows={3}
            value={description} onChange={(e) => setDescription(e.target.value)}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button
            variant="contained"
            disabled={!className.trim() || !assignmentName.trim()}
            onClick={handlePost}
          >
            Post
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}
