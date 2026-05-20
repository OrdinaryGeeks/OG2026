import {
  Alert, Box, Card, CardActionArea, CardContent, Chip,
  CircularProgress, Grid2 as Grid, LinearProgress, Stack, Typography,
} from '@mui/material';
import { ChurchOutlined, AutoStories } from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { SteepleEnrollment, SteepleTradition } from '../types';

export function SteeplePage() {
  const nav = useNavigate();
  const [traditions, setTraditions] = useState<SteepleTradition[]>([]);
  const [enrollments, setEnrollments] = useState<SteepleEnrollment[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    Promise.all([api.listTraditions(), api.myEnrollments()])
      .then(([t, e]) => { if (alive) { setTraditions(t); setEnrollments(e); } })
      .catch(err => { if (alive) setError(errorMessage(err)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, []);

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }

  return (
    <Stack spacing={4}>
      <Box>
        <Stack direction="row" alignItems="center" spacing={1.5} mb={1}>
          <ChurchOutlined fontSize="large" color="primary" />
          <Typography variant="h4" fontWeight={700}>The Steeple</Typography>
        </Stack>
        <Typography color="text.secondary" sx={{ maxWidth: 720 }}>
          A small place inside the app for the part of being human that isn't body or mind. Sign up to spend a
          handful of days inside any of four enduring traditions — Christianity, Islam, Hinduism, Buddhism.
          Short primary-source readings, an open question to sit with, and a private space to write what comes up.
        </Typography>
      </Box>

      {error && <Alert severity="error">{error}</Alert>}

      {enrollments.length > 0 && (
        <Box>
          <Typography variant="h6" fontWeight={600} gutterBottom>
            Where you left off
          </Typography>
          <Grid container spacing={2}>
            {enrollments.map(e => (
              <Grid key={e.id} size={{ xs: 12, sm: 6 }}>
                <Card variant="outlined">
                  <CardActionArea onClick={() => nav(`/tlife/steeple/tracks/${e.trackId}`)}>
                    <CardContent>
                      <Stack direction="row" alignItems="center" spacing={1} mb={0.5}>
                        <AutoStories fontSize="small" color="action" />
                        <Typography variant="caption" color="text.secondary">
                          {e.traditionName}
                        </Typography>
                      </Stack>
                      <Typography variant="subtitle1" fontWeight={600}>
                        {e.trackName}
                      </Typography>
                      <Typography variant="body2" color="text.secondary" gutterBottom>
                        Day {Math.min(e.currentDay, e.durationDays)} of {e.durationDays} · {e.completedLessons} completed
                      </Typography>
                      <LinearProgress
                        variant="determinate"
                        value={Math.min(100, (e.completedLessons / e.durationDays) * 100)}
                      />
                    </CardContent>
                  </CardActionArea>
                </Card>
              </Grid>
            ))}
          </Grid>
        </Box>
      )}

      <Box>
        <Typography variant="h6" fontWeight={600} gutterBottom>
          Choose a tradition
        </Typography>
        <Grid container spacing={2}>
          {traditions.map(t => (
            <Grid key={t.slug} size={{ xs: 12, sm: 6 }}>
              <Card
                variant="outlined"
                sx={{ borderLeft: `4px solid ${t.color}` }}
              >
                <CardActionArea onClick={() => nav(`/tlife/steeple/traditions/${t.slug}`)}>
                  <CardContent>
                    <Typography variant="h6" fontWeight={600}>{t.name}</Typography>
                    <Typography variant="body2" color="text.secondary" sx={{
                      display: '-webkit-box',
                      WebkitLineClamp: 4,
                      WebkitBoxOrient: 'vertical',
                      overflow: 'hidden',
                    }}>
                      {t.description}
                    </Typography>
                    <Chip
                      size="small"
                      label={`${t.trackCount} track${t.trackCount === 1 ? '' : 's'}`}
                      sx={{ mt: 1.5 }}
                    />
                  </CardContent>
                </CardActionArea>
              </Card>
            </Grid>
          ))}
        </Grid>
      </Box>
    </Stack>
  );
}
