import {
  Alert, Box, Button, Card, CardActionArea, CardContent, Chip,
  CircularProgress, Grid2 as Grid, Stack, Typography,
} from '@mui/material';
import {
  Psychology, Search as SearchIcon, Shuffle, EmojiObjects,
  LocalFireDepartment, GridOn,
} from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { MindStats, MindWordList } from '../types';

export function MindPage() {
  const nav = useNavigate();
  const [lists, setLists] = useState<MindWordList[]>([]);
  const [stats, setStats] = useState<MindStats | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    Promise.all([api.listWordLists(), api.mindStats()])
      .then(([l, s]) => { if (alive) { setLists(l); setStats(s); } })
      .catch(e => { if (alive) setError(errorMessage(e)); })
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
          <Psychology fontSize="large" color="primary" />
          <Typography variant="h4" fontWeight={700}>Mental Challenges</Typography>
        </Stack>
        <Typography color="text.secondary" sx={{ maxWidth: 720 }}>
          A few minutes of word play and brain-teasers — the mind pillar of the four. Word searches and
          scrambles draw from themed word lists; brain teasers reveal one hint at a time when you ask.
        </Typography>
      </Box>

      {error && <Alert severity="error">{error}</Alert>}

      {stats && (stats.wordSearchesCompleted + stats.wordScramblesCompleted + stats.brainTeasersAttempted) > 0 && (
        <Card variant="outlined">
          <CardContent>
            <Stack direction="row" spacing={3} flexWrap="wrap" alignItems="center">
              <Box display="flex" alignItems="center" gap={1}>
                <LocalFireDepartment color="warning" />
                <Typography variant="h5" fontWeight={700}>{stats.currentStreakDays}</Typography>
                <Typography color="text.secondary">day streak</Typography>
              </Box>
              <Chip label={`${stats.wordSearchesCompleted} word searches`} />
              <Chip label={`${stats.wordScramblesCompleted} scrambles`} />
              <Chip label={`${stats.brainTeasersGotIt}/${stats.brainTeasersAttempted} teasers solved`} />
            </Stack>
          </CardContent>
        </Card>
      )}

      <Box>
        <Typography variant="h6" fontWeight={600} gutterBottom>
          Quick play
        </Typography>
        <Grid container spacing={2}>
          <Grid size={{ xs: 12, sm: 6, md: 4 }}>
            <Card variant="outlined">
              <CardActionArea onClick={() => nav('/tlife/mind/brain-teasers')}>
                <CardContent>
                  <EmojiObjects color="warning" />
                  <Typography variant="h6" mt={1}>Brain Teasers</Typography>
                  <Typography variant="body2" color="text.secondary">
                    Riddles, logic, lateral thinking. Hint and answer reveal on tap.
                  </Typography>
                </CardContent>
              </CardActionArea>
            </Card>
          </Grid>
          <Grid size={{ xs: 12, sm: 6, md: 4 }}>
            <Card variant="outlined">
              <CardActionArea onClick={() => nav('/tlife/mind/crosswords')}>
                <CardContent>
                  <GridOn color="primary" />
                  <Typography variant="h6" mt={1}>Crosswords</Typography>
                  <Typography variant="body2" color="text.secondary">
                    Interlocking word puzzles authored for this app — themed to body, mind, spirit.
                  </Typography>
                </CardContent>
              </CardActionArea>
            </Card>
          </Grid>
        </Grid>
      </Box>

      <Box>
        <Typography variant="h6" fontWeight={600} gutterBottom>
          Pick a word list
        </Typography>
        <Typography variant="body2" color="text.secondary" mb={2}>
          Each list powers both a word-search and a word-scramble — choose your mode after picking the theme.
        </Typography>
        <Grid container spacing={2}>
          {lists.map(l => (
            <Grid key={l.id} size={{ xs: 12, sm: 6, md: 4 }}>
              <Card variant="outlined">
                <CardContent>
                  <Typography variant="subtitle1" fontWeight={600}>{l.name}</Typography>
                  <Typography variant="body2" color="text.secondary" sx={{ minHeight: 40 }}>
                    {l.description}
                  </Typography>
                  <Stack direction="row" spacing={1} mt={1} flexWrap="wrap">
                    <Chip size="small" label={l.category} variant="outlined" />
                    <Chip size="small" label={`${l.wordCount} words`} variant="outlined" />
                  </Stack>
                  <Stack direction="row" spacing={1} mt={2}>
                    <Button size="small" variant="outlined" startIcon={<SearchIcon />}
                      onClick={() => nav(`/tlife/mind/word-search/${l.id}`)}>
                      Search
                    </Button>
                    <Button size="small" variant="outlined" startIcon={<Shuffle />}
                      onClick={() => nav(`/tlife/mind/word-scramble/${l.id}`)}>
                      Scramble
                    </Button>
                  </Stack>
                </CardContent>
              </Card>
            </Grid>
          ))}
        </Grid>
      </Box>
    </Stack>
  );
}
