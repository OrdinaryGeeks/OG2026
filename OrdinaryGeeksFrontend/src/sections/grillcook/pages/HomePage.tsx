import { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Alert, Box, Button, Card, CardActionArea, CardContent, Chip, Grid2 as Grid, Paper,
  Stack, Typography, LinearProgress,
} from '@mui/material';
import OutdoorGrillIcon from '@mui/icons-material/OutdoorGrill';
import LocalLibraryIcon from '@mui/icons-material/LocalLibrary';
import HistoryIcon from '@mui/icons-material/History';
import RestaurantIcon from '@mui/icons-material/Restaurant';
import { useShallow } from 'zustand/react/shallow';
import {
  useGrillCookStore, selectActiveSessions, selectCompletedSessions,
} from '../store/grillcookStore';
import { entryTitle, fmtMinutes, fmtTemp, methodLabel } from '../lib/format';

export function HomePage() {
  const nav = useNavigate();
  const entries          = useGrillCookStore(s => s.entries);
  const entriesStatus    = useGrillCookStore(s => s.entriesStatus);
  const refreshEntries   = useGrillCookStore(s => s.refreshEntries);
  const refreshSessions  = useGrillCookStore(s => s.refreshSessions);
  const sessionsStatus   = useGrillCookStore(s => s.sessionsStatus);
  const sessionsError    = useGrillCookStore(s => s.sessionsError);
  const entriesError     = useGrillCookStore(s => s.entriesError);
  const active           = useGrillCookStore(useShallow(selectActiveSessions));
  const completed        = useGrillCookStore(useShallow(selectCompletedSessions));

  useEffect(() => {
    if (entriesStatus === 'idle')  refreshEntries();
    if (sessionsStatus === 'idle') refreshSessions();
  }, [entriesStatus, sessionsStatus, refreshEntries, refreshSessions]);

  const userEntries   = entries.filter(e => e.source === 'user').length;
  const systemEntries = entries.filter(e => e.source === 'system').length;

  return (
    <Stack spacing={3}>
      {(entriesStatus === 'loading' || sessionsStatus === 'loading') && <LinearProgress />}
      {entriesError  && <Alert severity="error">{entriesError}</Alert>}
      {sessionsError && <Alert severity="error">{sessionsError}</Alert>}

      {/* Active sessions banner */}
      {active.length > 0 && (
        <Paper sx={{ p: 2, borderColor: 'secondary.main', borderWidth: 2 }}>
          <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 1 }}>
            <OutdoorGrillIcon sx={{ color: 'secondary.main' }} />
            <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
              You have {active.length === 1 ? 'a cook' : `${active.length} cooks`} in progress
            </Typography>
          </Stack>
          <Stack spacing={1}>
            {active.map(s => (
              <Card key={s.id} variant="outlined">
                <CardActionArea onClick={() => nav(`/grillcook/cook/${s.id}`)}>
                  <CardContent sx={{ py: 1.5 }}>
                    <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ flexWrap: 'wrap', gap: 1 }}>
                      <Box>
                        <Typography variant="body1" sx={{ fontWeight: 600 }}>
                          {entryTitle({ food: s.food, cut: s.cut })}
                        </Typography>
                        <Stack direction="row" spacing={1} sx={{ mt: 0.5 }}>
                          <Chip size="small" label={methodLabel(s.method)} />
                          {s.targetTempF != null && <Chip size="small" label={`Target ${fmtTemp(s.targetTempF)}`} variant="outlined" />}
                          {s.targetTimeMinutes != null && <Chip size="small" label={`Target ${fmtMinutes(s.targetTimeMinutes)}`} variant="outlined" />}
                        </Stack>
                      </Box>
                      <Button variant="contained" color="secondary" size="small">Open</Button>
                    </Stack>
                  </CardContent>
                </CardActionArea>
              </Card>
            ))}
          </Stack>
        </Paper>
      )}

      <Typography variant="h5">Grill-Cook Optimizer</Typography>

      <Grid container spacing={2}>
        <Grid size={{ xs: 12, sm: 6, md: 3 }}>
          <Card>
            <CardActionArea onClick={() => nav('/grillcook/cook')}>
              <CardContent>
                <RestaurantIcon sx={{ color: 'secondary.main', fontSize: 32 }} />
                <Typography variant="h6" sx={{ mt: 1 }}>Cook Now</Typography>
                <Typography variant="caption" color="text.secondary">
                  Start a live session with a timer and target tracking.
                </Typography>
              </CardContent>
            </CardActionArea>
          </Card>
        </Grid>
        <Grid size={{ xs: 12, sm: 6, md: 3 }}>
          <Card>
            <CardActionArea onClick={() => nav('/grillcook/knowledge')}>
              <CardContent>
                <LocalLibraryIcon sx={{ color: 'primary.main', fontSize: 32 }} />
                <Typography variant="h6" sx={{ mt: 1 }}>Knowledge</Typography>
                <Typography variant="caption" color="text.secondary">
                  Browse curated cards and add your own.
                </Typography>
              </CardContent>
            </CardActionArea>
          </Card>
        </Grid>
        <Grid size={{ xs: 12, sm: 6, md: 3 }}>
          <Card>
            <CardActionArea onClick={() => nav('/grillcook/history')}>
              <CardContent>
                <HistoryIcon sx={{ color: 'info.main', fontSize: 32 }} />
                <Typography variant="h6" sx={{ mt: 1 }}>History</Typography>
                <Typography variant="caption" color="text.secondary">
                  {completed.length} completed cook{completed.length === 1 ? '' : 's'}.
                </Typography>
              </CardContent>
            </CardActionArea>
          </Card>
        </Grid>
        <Grid size={{ xs: 12, sm: 6, md: 3 }}>
          <Card>
            <CardContent>
              <OutdoorGrillIcon sx={{ color: 'text.secondary', fontSize: 32 }} />
              <Typography variant="h6" sx={{ mt: 1 }}>Library</Typography>
              <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
                {systemEntries} curated cards
              </Typography>
              <Typography variant="caption" color="text.secondary">
                {userEntries} of your own
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Empty hint */}
      {entriesStatus === 'success' && entries.length === 0 && (
        <Alert severity="info">
          Library hasn't loaded any cards yet. If this persists, the seed
          hosted service may not have run on the backend — check the API logs.
        </Alert>
      )}
    </Stack>
  );
}
