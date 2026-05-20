import {
  Alert, Box, Card, CardActionArea, CardContent, Chip,
  CircularProgress, Grid2 as Grid, IconButton, Stack, Typography,
} from '@mui/material';
import { ArrowBack, CheckCircle, GridOn } from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { CrosswordPuzzleSummary } from '../types';

export function CrosswordsPage() {
  const nav = useNavigate();
  const [list, setList] = useState<CrosswordPuzzleSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    api.listCrosswords()
      .then(rows => { if (alive) setList(rows); })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, []);

  return (
    <Stack spacing={3}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav('/tlife/mind')}><ArrowBack /></IconButton>
        <Stack direction="row" alignItems="center" spacing={1.5}>
          <GridOn color="primary" />
          <Typography variant="h4" fontWeight={700}>Crosswords</Typography>
        </Stack>
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}

      {loading ? (
        <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>
      ) : list.length === 0 ? (
        <Card variant="outlined">
          <CardContent>
            <Typography color="text.secondary">
              No crosswords are published yet. Check back soon.
            </Typography>
          </CardContent>
        </Card>
      ) : (
        <Grid container spacing={2}>
          {list.map(p => (
            <Grid key={p.id} size={{ xs: 12, sm: 6, md: 4 }}>
              <Card variant="outlined">
                <CardActionArea onClick={() => nav(`/tlife/mind/crosswords/${p.id}`)}>
                  <CardContent>
                    <Stack direction="row" alignItems="center" justifyContent="space-between">
                      <Typography variant="h6" fontWeight={600}>{p.name}</Typography>
                      {p.completed && <CheckCircle color="success" />}
                    </Stack>
                    <Typography variant="body2" color="text.secondary" sx={{ minHeight: 40 }}>
                      {p.description || 'No description.'}
                    </Typography>
                    <Stack direction="row" spacing={1} mt={1.5} flexWrap="wrap">
                      <Chip size="small" label={p.category} variant="outlined" />
                      <Chip size="small"
                        label={'★'.repeat(p.difficulty) + '☆'.repeat(5 - p.difficulty)}
                        variant="outlined" />
                      <Chip size="small" label={`${p.entryCount} clues`} variant="outlined" />
                    </Stack>
                    {p.bestDurationMs && (
                      <Typography variant="caption" color="text.secondary" mt={1.5} display="block">
                        Your best: {formatMs(p.bestDurationMs)}
                      </Typography>
                    )}
                  </CardContent>
                </CardActionArea>
              </Card>
            </Grid>
          ))}
        </Grid>
      )}
    </Stack>
  );
}

function formatMs(ms: number): string {
  const total = Math.round(ms / 1000);
  const m = Math.floor(total / 60);
  const s = total % 60;
  return `${m}:${s.toString().padStart(2, '0')}`;
}
