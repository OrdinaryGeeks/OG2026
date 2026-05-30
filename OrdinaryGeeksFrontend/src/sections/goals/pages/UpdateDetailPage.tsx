import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import {
  Alert, Button, Card, CardContent, CircularProgress, Divider, Stack, TextField, Typography,
} from '@mui/material';
import { goalsApi, type Comment, type GoalUpdate } from '../api';
import { PostCard } from '../components/PostCard';

export function UpdateDetailPage() {
  const { id = '' } = useParams();
  const [update, setUpdate] = useState<GoalUpdate | null>(null);
  const [comments, setComments] = useState<Comment[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [body, setBody] = useState('');
  const [busy, setBusy] = useState(false);

  async function load() {
    setLoading(true);
    setError(null);
    try {
      const [u, c] = await Promise.all([goalsApi.getUpdate(id), goalsApi.listComments(id)]);
      setUpdate(u);
      setComments(c);
    } catch {
      setError('Could not load this post.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { void load(); }, [id]);

  async function add() {
    if (!body.trim()) return;
    setBusy(true);
    try {
      await goalsApi.addComment(id, body.trim());
      setBody('');
      setComments(await goalsApi.listComments(id));
    } finally {
      setBusy(false);
    }
  }

  if (loading) return <CircularProgress />;
  if (error || !update) return <Alert severity="error">{error ?? 'Post not found.'}</Alert>;

  return (
    <Stack spacing={2}>
      <PostCard update={update} />

      <Divider textAlign="left"><Typography variant="overline">Comments</Typography></Divider>

      {comments.length === 0
        ? <Typography color="text.secondary">No comments yet.</Typography>
        : comments.map((c) => (
          <Card key={c.id} variant="outlined">
            <CardContent sx={{ py: 1.5 }}>
              <Typography variant="subtitle2" color="text.secondary">
                {c.authorDisplayName ?? 'Someone'} · {new Date(c.createdAt).toLocaleString()}
              </Typography>
              <Typography variant="body2" sx={{ whiteSpace: 'pre-wrap' }}>{c.body}</Typography>
            </CardContent>
          </Card>
        ))}

      <Stack direction="row" spacing={1}>
        <TextField
          fullWidth size="small" placeholder="Add a comment…" value={body}
          onChange={(e) => setBody(e.target.value)}
          onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); void add(); } }}
        />
        <Button variant="contained" onClick={() => void add()} disabled={busy}>Send</Button>
      </Stack>
    </Stack>
  );
}
