import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Alert,
  Box,
  Button,
  List,
  ListItemButton,
  ListItemText,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material';
import {
  EVENT_MODE_TO_NUM,
  EventMode,
  GAME_TYPE_LABEL,
  GAME_TYPE_TO_NUM,
  GameType,
  vcApi,
} from '../api';

const GAMES: GameType[] = [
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

const MODES: EventMode[] = ['Against', 'With', 'Either'];

export function HostEventPage() {
  const nav = useNavigate();
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [gameType, setGameType] = useState<GameType>('Basketball');
  const [gameLabel, setGameLabel] = useState('');
  const [mode, setMode] = useState<EventMode>('Against');
  const [venueName, setVenueName] = useState('');
  const [address, setAddress] = useState('');
  const [latitude, setLatitude] = useState('');
  const [longitude, setLongitude] = useState('');
  const [startsAt, setStartsAt] = useState('');
  const [maxPlayers, setMaxPlayers] = useState('');
  const [busy, setBusy] = useState(false);
  const [err, setErr] = useState<string | null>(null);
  const [geocoding, setGeocoding] = useState(false);
  const [geoResults, setGeoResults] = useState<
    { displayName: string; latitude: number; longitude: number }[] | null
  >(null);

  const useMyLocation = () => {
    if (!navigator.geolocation) return;
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        setLatitude(String(pos.coords.latitude));
        setLongitude(String(pos.coords.longitude));
      },
      () => setErr('Location request was denied. Type the coords manually.'),
    );
  };

  const findFromAddress = async () => {
    const q = `${venueName.trim()} ${address.trim()}`.trim();
    if (q.length < 3) {
      setErr('Type a venue or address first (3+ chars).');
      return;
    }
    setGeocoding(true);
    setErr(null);
    try {
      const results = await vcApi.geocode(q, 5);
      if (results.length === 0) {
        setErr('No matches for that address. Try refining it or use "Use my location".');
        setGeoResults(null);
        return;
      }
      if (results.length === 1) {
        // Single match — autofill and skip the picker.
        applyGeocode(results[0]);
        setGeoResults(null);
      } else {
        setGeoResults(results);
      }
    } catch (e) {
      setErr(e instanceof Error ? e.message : 'Geocoding failed.');
    } finally {
      setGeocoding(false);
    }
  };

  const applyGeocode = (pick: { displayName: string; latitude: number; longitude: number }) => {
    setLatitude(String(pick.latitude));
    setLongitude(String(pick.longitude));
    // Only replace the address field if the user hadn't typed one yet, so a
    // careful venue name isn't overwritten by the noisy Nominatim string.
    if (!address.trim()) setAddress(pick.displayName);
    setGeoResults(null);
  };

  const submit = async () => {
    setErr(null);
    if (!title.trim() || !startsAt || !latitude || !longitude) {
      setErr('Title, start time, and location are required.');
      return;
    }
    setBusy(true);
    try {
      const detail = await vcApi.createEvent({
        title: title.trim(),
        description: description.trim() || null,
        gameType: GAME_TYPE_TO_NUM[gameType],
        gameLabel: gameLabel.trim() || null,
        mode: EVENT_MODE_TO_NUM[mode],
        venueName: venueName.trim() || null,
        address: address.trim() || null,
        latitude: Number(latitude),
        longitude: Number(longitude),
        // datetime-local control yields a "YYYY-MM-DDTHH:mm" string in
        // the user's local time zone with no offset. We send it as-is and
        // the backend reads it as UTC if no offset is attached — append
        // the local timezone so the API's `StartsAt > UtcNow` check uses
        // the right wall-clock instant.
        startsAt: new Date(startsAt).toISOString(),
        maxPlayers: maxPlayers ? Math.max(1, Number(maxPlayers)) : null,
      });
      nav(`/versusconnect/events/${detail.summary.eventId}`);
    } catch (e: unknown) {
      const message =
        e && typeof e === 'object' && 'message' in e ? String((e as { message: unknown }).message) : 'Failed to create event.';
      setErr(message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Box maxWidth={600}>
      <Typography variant="h5" mb={2}>
        Host an event
      </Typography>
      {err && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {err}
        </Alert>
      )}
      <Stack spacing={2}>
        <TextField label="Title" value={title} onChange={(e) => setTitle(e.target.value)} required />
        <TextField
          label="Description"
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          multiline
          minRows={2}
        />
        <Stack direction="row" spacing={2}>
          <TextField select label="Game" value={gameType} onChange={(e) => setGameType(e.target.value as GameType)} fullWidth>
            {GAMES.map((g) => (
              <MenuItem key={g} value={g}>
                {GAME_TYPE_LABEL[g]}
              </MenuItem>
            ))}
          </TextField>
          <TextField label="Specifics" placeholder="3v3, Catan, Smash, ..." value={gameLabel} onChange={(e) => setGameLabel(e.target.value)} fullWidth />
        </Stack>
        <TextField select label="Mode" value={mode} onChange={(e) => setMode(e.target.value as EventMode)}>
          {MODES.map((m) => (
            <MenuItem key={m} value={m}>
              {m === 'Against' ? 'Against each other' : m === 'With' ? 'With each other (co-op)' : 'Either / decide on the day'}
            </MenuItem>
          ))}
        </TextField>
        <TextField label="Venue" value={venueName} onChange={(e) => setVenueName(e.target.value)} />
        <Stack direction="row" spacing={1} alignItems="center">
          <TextField
            label="Address"
            value={address}
            onChange={(e) => setAddress(e.target.value)}
            fullWidth
            helperText="Type any address and hit Find to set the location automatically."
          />
          <Button onClick={findFromAddress} disabled={geocoding}>
            {geocoding ? 'Finding…' : 'Find'}
          </Button>
        </Stack>
        {geoResults && (
          <Paper variant="outlined">
            <Typography variant="body2" sx={{ px: 2, pt: 1, color: 'text.secondary' }}>
              Pick the right match:
            </Typography>
            <List dense>
              {geoResults.map((r, i) => (
                <ListItemButton key={i} onClick={() => applyGeocode(r)}>
                  <ListItemText
                    primary={r.displayName}
                    secondary={`${r.latitude.toFixed(5)}, ${r.longitude.toFixed(5)}`}
                  />
                </ListItemButton>
              ))}
            </List>
          </Paper>
        )}
        <Stack direction="row" spacing={2} alignItems="center">
          <TextField label="Latitude" value={latitude} onChange={(e) => setLatitude(e.target.value)} type="number" />
          <TextField label="Longitude" value={longitude} onChange={(e) => setLongitude(e.target.value)} type="number" />
          <Button onClick={useMyLocation}>Use my location</Button>
        </Stack>
        <TextField
          label="Starts at"
          type="datetime-local"
          value={startsAt}
          onChange={(e) => setStartsAt(e.target.value)}
          slotProps={{ inputLabel: { shrink: true } }}
        />
        <TextField label="Max players (optional)" value={maxPlayers} onChange={(e) => setMaxPlayers(e.target.value)} type="number" />
        <Button variant="contained" onClick={submit} disabled={busy}>
          {busy ? 'Creating…' : 'Create event'}
        </Button>
      </Stack>
    </Box>
  );
}
