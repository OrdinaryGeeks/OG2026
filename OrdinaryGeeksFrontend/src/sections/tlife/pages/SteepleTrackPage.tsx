import {
  Alert, Box, Button, Card, CardContent, Chip,
  CircularProgress, IconButton, LinearProgress, List, ListItemButton,
  ListItemIcon, ListItemText, Stack, Typography,
} from '@mui/material';
import {
  ArrowBack, CheckCircle, Lock as LockIcon, RadioButtonUnchecked,
} from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { SteepleTrackDetail } from '../types';

export function SteepleTrackPage() {
  const { id = '' } = useParams<{ id: string }>();
  const nav = useNavigate();
  const [data, setData] = useState<SteepleTrackDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [enrolling, setEnrolling] = useState(false);

  async function refresh() {
    setError(null);
    try { setData(await api.getTrack(id)); }
    catch (e) { setError(errorMessage(e)); }
  }

  useEffect(() => {
    let alive = true;
    setLoading(true);
    api.getTrack(id)
      .then(d => { if (alive) setData(d); })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [id]);

  async function enroll() {
    setEnrolling(true);
    try {
      await api.enroll(id);
      await refresh();
    } catch (e) {
      setError(errorMessage(e));
    } finally { setEnrolling(false); }
  }

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }
  if (error || !data) {
    return <Alert severity="error">{error ?? 'Track not found.'}</Alert>;
  }

  const { track, traditionName, traditionColor, teacherNote, lessons } = data;
  const completedCount = lessons.filter(l => l.completed).length;
  const pct = (completedCount / track.durationDays) * 100;

  return (
    <Stack spacing={3}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav(`/tlife/steeple/traditions/${track.traditionSlug}`)}>
          <ArrowBack />
        </IconButton>
        <Box flexGrow={1}>
          <Typography variant="caption" color="text.secondary">{traditionName}</Typography>
          <Typography variant="h4" fontWeight={700}>{track.name}</Typography>
        </Box>
      </Stack>

      <Card variant="outlined" sx={{ borderLeft: `4px solid ${traditionColor}` }}>
        <CardContent>
          <Typography variant="body1">{track.description}</Typography>
          <Stack direction="row" spacing={1} mt={2}>
            <Chip size="small" label={`${track.durationDays} days`} variant="outlined" />
            <Chip size="small" label={track.level} variant="outlined" />
          </Stack>
          <Typography variant="caption" color="text.secondary" mt={2} display="block">
            Source: {track.sourceAttribution}
          </Typography>
        </CardContent>
      </Card>

      <Alert severity="info"><strong>A note before you begin.</strong> {teacherNote}</Alert>

      {!track.enrolled ? (
        <Box>
          <Button
            variant="contained"
            size="large"
            onClick={enroll}
            disabled={enrolling}
            sx={{ bgcolor: traditionColor, '&:hover': { bgcolor: traditionColor, opacity: 0.9 } }}
          >
            {enrolling ? 'Enrolling…' : 'Begin this track'}
          </Button>
          <Typography variant="caption" color="text.secondary" display="block" mt={1}>
            One short reading per day. You can leave any time.
          </Typography>
        </Box>
      ) : (
        <Box>
          <Stack direction="row" alignItems="center" justifyContent="space-between" mb={1}>
            <Typography variant="body2" color="text.secondary">
              {completedCount} of {track.durationDays} lessons complete
            </Typography>
            <Typography variant="body2" color="text.secondary">
              {Math.round(pct)}%
            </Typography>
          </Stack>
          <LinearProgress variant="determinate" value={pct} sx={{ height: 8, borderRadius: 4 }} />
        </Box>
      )}

      <Box>
        <Typography variant="h6" fontWeight={600} gutterBottom>
          Days
        </Typography>
        <List>
          {lessons.map(l => (
            <ListItemButton
              key={l.id}
              disabled={!l.unlocked}
              onClick={() => nav(`/tlife/steeple/lessons/${l.id}`)}
            >
              <ListItemIcon>
                {l.completed
                  ? <CheckCircle color="success" />
                  : l.unlocked
                    ? <RadioButtonUnchecked />
                    : <LockIcon color="disabled" />}
              </ListItemIcon>
              <ListItemText
                primary={`Day ${l.dayNumber} — ${l.title}`}
                secondary={l.sourceReference}
              />
            </ListItemButton>
          ))}
        </List>
      </Box>
    </Stack>
  );
}
