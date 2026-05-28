import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import {
  Alert,
  Box,
  Button,
  Card,
  CardActionArea,
  CardContent,
  Chip,
  CircularProgress,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material';
import { EventSummary, GAME_TYPE_LABEL, GAME_TYPE_TO_NUM, GameType, vcApi } from '../api';

const GAME_OPTIONS: GameType[] = [
  'Basketball',
  'Volleyball',
  'Soccer',
  'Tennis',
  'Pickleball',
  'Golf',
  'CardGame',
  'BoardGame',
  'Videogame',
  'TabletopRpg',
  'Other',
];

export function NearbyEventsPage() {
  const [coords, setCoords] = useState<{ lat: number; lng: number } | null>(null);
  const [radiusKm, setRadiusKm] = useState(25);
  const [days, setDays] = useState(14);
  const [gameType, setGameType] = useState<GameType | ''>('');
  const [events, setEvents] = useState<EventSummary[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Ask the browser for location once on mount. The user always retains the
  // option to refuse and type in lat/lng (manual fallback below).
  useEffect(() => {
    if (!navigator.geolocation) return;
    navigator.geolocation.getCurrentPosition(
      (pos) => setCoords({ lat: pos.coords.latitude, lng: pos.coords.longitude }),
      () => {
        /* user declined — manual fallback */
      },
      { enableHighAccuracy: false, timeout: 10000, maximumAge: 60_000 },
    );
  }, []);

  useEffect(() => {
    if (!coords) return;
    let cancelled = false;
    setLoading(true);
    setError(null);
    vcApi
      .nearby({
        latitude: coords.lat,
        longitude: coords.lng,
        radiusKm,
        days,
        gameType: gameType ? GAME_TYPE_TO_NUM[gameType] : undefined,
      })
      .then((list) => {
        if (!cancelled) setEvents(list);
      })
      .catch((e) => {
        if (!cancelled) setError(e?.message ?? 'Failed to load events.');
      })
      .finally(() => !cancelled && setLoading(false));
    return () => {
      cancelled = true;
    };
  }, [coords, radiusKm, days, gameType]);

  return (
    <Box>
      <Typography variant="h5" mb={2}>
        Events nearby
      </Typography>

      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} mb={2} alignItems={{ sm: 'center' }}>
        <TextField
          label="Latitude"
          value={coords?.lat ?? ''}
          onChange={(e) => setCoords({ lat: Number(e.target.value), lng: coords?.lng ?? 0 })}
          type="number"
          size="small"
          sx={{ width: 140 }}
        />
        <TextField
          label="Longitude"
          value={coords?.lng ?? ''}
          onChange={(e) => setCoords({ lat: coords?.lat ?? 0, lng: Number(e.target.value) })}
          type="number"
          size="small"
          sx={{ width: 140 }}
        />
        <TextField
          label="Radius (km)"
          value={radiusKm}
          onChange={(e) => setRadiusKm(Math.max(1, Number(e.target.value)))}
          type="number"
          size="small"
          sx={{ width: 130 }}
        />
        <TextField
          label="Days ahead"
          value={days}
          onChange={(e) => setDays(Math.max(1, Number(e.target.value)))}
          type="number"
          size="small"
          sx={{ width: 130 }}
        />
        <TextField
          select
          label="Game"
          value={gameType}
          onChange={(e) => setGameType(e.target.value as GameType | '')}
          size="small"
          sx={{ width: 180 }}
        >
          <MenuItem value="">All</MenuItem>
          {GAME_OPTIONS.map((g) => (
            <MenuItem key={g} value={g}>
              {GAME_TYPE_LABEL[g]}
            </MenuItem>
          ))}
        </TextField>
        <Button component={RouterLink} to="/versusconnect/host" variant="contained">
          Host an event
        </Button>
      </Stack>

      {!coords && (
        <Alert severity="info">Allow location access, or type a latitude/longitude above to search.</Alert>
      )}
      {error && <Alert severity="error">{error}</Alert>}
      {loading && <CircularProgress size={20} />}

      {events.length === 0 && coords && !loading && (
        <Typography color="text.secondary">No events within {radiusKm} km in the next {days} days.</Typography>
      )}

      <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', md: '1fr 1fr 1fr' }, gap: 2 }}>
        {events.map((e) => (
          <Card key={e.eventId}>
            <CardActionArea component={RouterLink} to={`/versusconnect/events/${e.eventId}`}>
              <CardContent>
                <Stack direction="row" justifyContent="space-between" alignItems="flex-start">
                  <Typography variant="h6">{e.title}</Typography>
                  <Chip size="small" label={`${e.distanceKm.toFixed(1)} km`} />
                </Stack>
                <Typography variant="body2" color="text.secondary">
                  {GAME_TYPE_LABEL[e.gameType]}
                  {e.gameLabel ? ` · ${e.gameLabel}` : ''} · {e.mode}
                </Typography>
                <Typography variant="body2" sx={{ mt: 1 }}>
                  {new Date(e.startsAt).toLocaleString()}
                </Typography>
                {e.venueName && (
                  <Typography variant="body2" color="text.secondary">
                    {e.venueName}
                  </Typography>
                )}
                <Typography variant="caption" color="text.secondary">
                  Hosted by {e.hostDisplayName} · {e.goingCount} going
                  {e.maxPlayers ? ` / ${e.maxPlayers}` : ''}
                </Typography>
              </CardContent>
            </CardActionArea>
          </Card>
        ))}
      </Box>
    </Box>
  );
}
