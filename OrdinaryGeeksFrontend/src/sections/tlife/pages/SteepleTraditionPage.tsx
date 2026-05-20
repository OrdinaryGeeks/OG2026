import {
  Alert, Box, Card, CardActionArea, CardContent, Chip,
  CircularProgress, IconButton, Stack, Typography,
} from '@mui/material';
import { ArrowBack } from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { SteepleTradition, SteepleTrackSummary } from '../types';

export function SteepleTraditionPage() {
  const { slug = '' } = useParams<{ slug: string }>();
  const nav = useNavigate();
  const [tradition, setTradition] = useState<SteepleTradition | null>(null);
  const [tracks, setTracks] = useState<SteepleTrackSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    Promise.all([api.listTraditions(), api.listTracksInTradition(slug)])
      .then(([all, tr]) => {
        if (!alive) return;
        setTradition(all.find(t => t.slug === slug) ?? null);
        setTracks(tr);
      })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [slug]);

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }
  if (error || !tradition) {
    return <Alert severity="error">{error ?? 'Tradition not found.'}</Alert>;
  }

  return (
    <Stack spacing={3}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav('/tlife/steeple')}><ArrowBack /></IconButton>
        <Typography variant="h4" fontWeight={700}>{tradition.name}</Typography>
      </Stack>

      <Typography color="text.secondary" sx={{ maxWidth: 760 }}>
        {tradition.description}
      </Typography>

      <Alert severity="info" sx={{ maxWidth: 760 }}>
        <strong>A note before you begin.</strong> {tradition.teacherNote}
      </Alert>

      <Box>
        <Typography variant="h6" fontWeight={600} gutterBottom>
          Tracks
        </Typography>
        {tracks.length === 0 ? (
          <Typography color="text.secondary">No tracks published yet for this tradition.</Typography>
        ) : (
          <Stack spacing={2}>
            {tracks.map(t => (
              <Card
                key={t.id}
                variant="outlined"
                sx={{ borderLeft: `4px solid ${tradition.color}` }}
              >
                <CardActionArea onClick={() => nav(`/tlife/steeple/tracks/${t.id}`)}>
                  <CardContent>
                    <Stack direction="row" alignItems="center" justifyContent="space-between">
                      <Typography variant="h6" fontWeight={600}>{t.name}</Typography>
                      {t.enrolled && (
                        <Chip size="small" color="success"
                          label={`Day ${Math.min(t.currentDay ?? 1, t.durationDays)} of ${t.durationDays}`} />
                      )}
                    </Stack>
                    <Typography variant="body2" color="text.secondary" mt={0.5}>
                      {t.description}
                    </Typography>
                    <Stack direction="row" spacing={1} mt={1.5} flexWrap="wrap">
                      <Chip size="small" label={`${t.durationDays} days`} variant="outlined" />
                      <Chip size="small" label={t.level} variant="outlined" />
                    </Stack>
                    <Typography variant="caption" color="text.secondary" mt={1.5} display="block">
                      Source: {t.sourceAttribution}
                    </Typography>
                  </CardContent>
                </CardActionArea>
              </Card>
            ))}
          </Stack>
        )}
      </Box>
    </Stack>
  );
}
