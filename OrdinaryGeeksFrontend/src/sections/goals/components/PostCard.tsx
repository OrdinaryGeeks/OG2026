import { Link } from 'react-router-dom';
import { Card, CardContent, Chip, ImageList, ImageListItem, Stack, Typography } from '@mui/material';
import type { GoalUpdate } from '../api';

function when(iso: string) {
  return new Date(iso).toLocaleString();
}

/** A single post/update. Used by the feed and by a goal's detail page. */
export function PostCard({ update, showGoal = true }: { update: GoalUpdate; showGoal?: boolean }) {
  const photos = update.photos ?? [];
  return (
    <Card variant="outlined">
      <CardContent>
        <Stack direction="row" justifyContent="space-between" alignItems="center" mb={1}>
          <Typography variant="subtitle2" color="text.secondary">
            {update.authorDisplayName ?? 'Someone'}
            {' · '}
            {when(update.createdAt)}
          </Typography>
          {showGoal && update.goalTitle && (
            <Chip
              size="small"
              label={update.goalTitle}
              component={Link}
              to={`/goals/goals/${update.goalId}`}
              clickable
            />
          )}
        </Stack>

        <Typography variant="body1" sx={{ whiteSpace: 'pre-wrap' }}>{update.body}</Typography>

        {photos.length > 0 && (
          <ImageList cols={Math.min(photos.length, 3)} gap={8} sx={{ mt: 1, mb: 0 }}>
            {photos.map((p) => (
              <ImageListItem key={p.id}>
                <img src={p.url} alt="" loading="lazy" style={{ borderRadius: 8 }} />
              </ImageListItem>
            ))}
          </ImageList>
        )}

        <Typography
          variant="body2"
          sx={{ mt: 1, display: 'inline-block' }}
          component={Link}
          to={`/goals/updates/${update.id}`}
        >
          {update.commentCount > 0 ? `${update.commentCount} comments` : 'Comment'}
        </Typography>
      </CardContent>
    </Card>
  );
}
