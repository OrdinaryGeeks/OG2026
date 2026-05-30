import { useEffect, useState } from 'react';
import { Alert, Button, CircularProgress, Stack, Typography } from '@mui/material';
import { goalsApi, type GoalUpdate } from '../api';
import { PostCard } from '../components/PostCard';

export function FeedPage() {
  const [items, setItems] = useState<GoalUpdate[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  async function load() {
    setLoading(true);
    setError(null);
    try {
      setItems(await goalsApi.feed());
    } catch {
      setError('Could not load your feed.');
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { void load(); }, []);

  if (loading) return <CircularProgress />;

  return (
    <Stack spacing={2}>
      <Typography variant="h5">Feed</Typography>
      {error && <Alert severity="error" action={<Button onClick={() => void load()}>Retry</Button>}>{error}</Alert>}
      {!error && items.length === 0 && (
        <Typography color="text.secondary">
          Nothing here yet. Post an update to a goal, or add friends to see their progress.
        </Typography>
      )}
      {items.map((u) => <PostCard key={u.id} update={u} />)}
    </Stack>
  );
}
