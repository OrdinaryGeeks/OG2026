import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Card, CardContent, Chip, Dialog,
  DialogActions, DialogContent, DialogTitle, Stack, TextField, Typography,
} from '@mui/material';
import { quizAlertsApi } from '../api/client';
import { useGroupStore } from '../store/groupStore';
import { GroupPicker } from '../components/GroupPicker';
import type { QuizAlert } from '../types';

export function QuizAlertsPage() {
  const groupId = useGroupStore((s) => s.activeGroupId);
  const [alerts, setAlerts] = useState<QuizAlert[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [open, setOpen] = useState(false);
  const [className, setClassName] = useState('');
  const [description, setDescription] = useState('');
  // datetime-local widget produces "YYYY-MM-DDTHH:mm" with no zone; we treat as local.
  const [expectedAt, setExpectedAt] = useState('');

  useEffect(() => {
    if (!groupId) { setAlerts([]); return; }
    let cancelled = false;
    setLoading(true); setError(null);
    quizAlertsApi.list(groupId)
      .then((rows) => { if (!cancelled) setAlerts(rows); })
      .catch((err) => { if (!cancelled) setError(err instanceof Error ? err.message : String(err)); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [groupId]);

  async function handlePost() {
    if (!groupId) return;
    const payload = {
      className: className.trim(),
      description: description.trim(),
      expectedAt: expectedAt ? new Date(expectedAt).toISOString() : null,
    };
    const a = await quizAlertsApi.create(groupId, payload);
    setAlerts((rows) => [a, ...rows]);
    setOpen(false); setClassName(''); setDescription(''); setExpectedAt('');
  }

  return (
    <Box>
      <Typography variant="h6">Quiz Alerts</Typography>
      <Typography variant="body2" color="text.secondary">
        Heard there's a pop quiz? Drop a heads-up so the group can study.
      </Typography>
      <GroupPicker />
      {!groupId ? null : (
        <Stack spacing={2}>
          <Stack direction="row" justifyContent="flex-end">
            <Button variant="contained" color="secondary" onClick={() => setOpen(true)}>Post alert</Button>
          </Stack>
          {error && <Alert severity="error">{error}</Alert>}
          {loading && <Typography color="text.secondary">Loading…</Typography>}
          {!loading && alerts.length === 0 && <Typography color="text.secondary">No quiz alerts yet.</Typography>}
          {alerts.map((a) => (
            <Card key={a.id} variant="outlined" sx={{ borderLeft: 4, borderLeftColor: 'secondary.main' }}>
              <CardContent>
                <Stack direction="row" spacing={1} alignItems="center">
                  <Chip size="small" color="secondary" label={a.className} />
                  {a.expectedAt && (
                    <Chip size="small" variant="outlined" label={`Expected ${new Date(a.expectedAt).toLocaleString()}`} />
                  )}
                </Stack>
                <Typography variant="body2" sx={{ mt: 1, whiteSpace: 'pre-wrap' }}>{a.description}</Typography>
                <Typography variant="caption" color="text.secondary">
                  {a.authorDisplayName} · {new Date(a.createdAt).toLocaleString()}
                </Typography>
              </CardContent>
            </Card>
          ))}
        </Stack>
      )}

      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>Post a quiz alert</DialogTitle>
        <DialogContent>
          <TextField
            margin="normal" label="Class" fullWidth required autoFocus
            value={className} onChange={(e) => setClassName(e.target.value)}
          />
          <TextField
            margin="normal" label="What's covered" fullWidth multiline minRows={3}
            value={description} onChange={(e) => setDescription(e.target.value)}
          />
          <TextField
            margin="normal" label="Expected when (optional)" type="datetime-local" fullWidth
            InputLabelProps={{ shrink: true }}
            value={expectedAt} onChange={(e) => setExpectedAt(e.target.value)}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" color="secondary" disabled={!className.trim()} onClick={handlePost}>Post</Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}
