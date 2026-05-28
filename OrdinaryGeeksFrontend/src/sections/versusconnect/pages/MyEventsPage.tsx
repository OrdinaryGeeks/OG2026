import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import {
  Alert,
  Box,
  Card,
  CardActionArea,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material';
import { EventSummary, GAME_TYPE_LABEL, vcApi } from '../api';

export function MyEventsPage() {
  const [events, setEvents] = useState<EventSummary[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    vcApi
      .mine()
      .then((list) => !cancelled && setEvents(list))
      .catch((e) => !cancelled && setError(e instanceof Error ? e.message : 'Failed.'))
      .finally(() => !cancelled && setLoading(false));
    return () => {
      cancelled = true;
    };
  }, []);

  if (loading) return <Typography>Loading…</Typography>;
  if (error) return <Alert severity="error">{error}</Alert>;

  return (
    <Box>
      <Typography variant="h5" mb={2}>
        My events
      </Typography>
      {events.length === 0 && (
        <Typography color="text.secondary">
          Nothing scheduled. Head to Nearby to find one, or Host to put one on the board.
        </Typography>
      )}
      <Stack spacing={2}>
        {events.map((e) => (
          <Card key={e.eventId}>
            <CardActionArea component={RouterLink} to={`/versusconnect/events/${e.eventId}`}>
              <CardContent>
                <Stack direction="row" justifyContent="space-between" alignItems="flex-start">
                  <Box>
                    <Typography variant="h6">{e.title}</Typography>
                    <Typography variant="body2" color="text.secondary">
                      {GAME_TYPE_LABEL[e.gameType]} · {new Date(e.startsAt).toLocaleString()}
                    </Typography>
                    {e.venueName && (
                      <Typography variant="body2" color="text.secondary">
                        {e.venueName}
                      </Typography>
                    )}
                  </Box>
                  <Chip
                    label={`${e.goingCount} going${e.maxPlayers ? ` / ${e.maxPlayers}` : ''}`}
                  />
                </Stack>
              </CardContent>
            </CardActionArea>
          </Card>
        ))}
      </Stack>
    </Box>
  );
}
