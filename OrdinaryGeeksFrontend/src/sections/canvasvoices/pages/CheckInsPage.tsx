import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Card, CardContent, Dialog, DialogActions, DialogContent,
  DialogTitle, IconButton, MenuItem, Stack, TextField, Typography,
} from '@mui/material';
import DeleteIcon from '@mui/icons-material/DeleteOutline';
import { cvApi, type CheckIn, type Group } from '../api';

export function CheckInsPage() {
  const [groups, setGroups] = useState<Group[]>([]);
  const [groupFilter, setGroupFilter] = useState<string>('');
  const [rows, setRows] = useState<CheckIn[]>([]);
  const [open, setOpen] = useState(false);

  async function refresh() {
    setRows(await cvApi.myCheckIns(groupFilter || undefined));
  }
  useEffect(() => { cvApi.listGroups(true).then(setGroups); }, []);
  useEffect(() => { refresh(); }, [groupFilter]);

  return (
    <Box>
      <Stack direction="row" gap={2} alignItems="center" mb={2}>
        <Typography variant="h5" sx={{ flexGrow: 1 }}>My check-ins</Typography>
        <TextField
          select size="small" value={groupFilter} sx={{ minWidth: 220 }}
          onChange={(e) => setGroupFilter(e.target.value)}
        >
          <MenuItem value="">All groups</MenuItem>
          {groups.map((g) => <MenuItem key={g.id} value={g.id}>{g.name}</MenuItem>)}
        </TextField>
        <Button variant="contained" onClick={() => setOpen(true)}>Check in here</Button>
      </Stack>
      {rows.length === 0 ? (
        <Typography color="text.secondary">No check-ins yet.</Typography>
      ) : (
        <Stack gap={1}>
          {rows.map((c) => (
            <Card key={c.id}>
              <CardContent>
                <Stack direction="row" alignItems="flex-start" gap={1}>
                  <Box flexGrow={1}>
                    <Typography variant="body2">
                      {new Date(c.capturedAt).toLocaleString()} · {c.latitude.toFixed(5)}, {c.longitude.toFixed(5)}
                    </Typography>
                    {c.notes && <Typography variant="body2" color="text.secondary">{c.notes}</Typography>}
                    {c.locationId && (
                      <Typography variant="caption" color="text.secondary">
                        Matched to a pinned location.
                      </Typography>
                    )}
                  </Box>
                  <IconButton size="small" onClick={async () => { await cvApi.deleteCheckIn(c.id); refresh(); }}>
                    <DeleteIcon fontSize="small" />
                  </IconButton>
                </Stack>
              </CardContent>
            </Card>
          ))}
        </Stack>
      )}
      <CheckInDialog
        open={open}
        onClose={() => setOpen(false)}
        onCreated={() => { refresh(); setOpen(false); }}
        groups={groups}
      />
    </Box>
  );
}

function CheckInDialog(props: { open: boolean; onClose: () => void; onCreated: () => void; groups: Group[] }) {
  const [groupId, setGroupId] = useState<string>('');
  const [lat, setLat] = useState('');
  const [lon, setLon] = useState('');
  const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!props.open) return;
    if (!navigator.geolocation) {
      setError('Geolocation is not available in this browser.');
      return;
    }
    // Pull current position on dialog open so the canvasser can confirm
    // the pin before submitting (vs. silently sending location).
    navigator.geolocation.getCurrentPosition(
      (p) => {
        setLat(String(p.coords.latitude));
        setLon(String(p.coords.longitude));
        setError(null);
      },
      (err) => setError(`Geolocation failed: ${err.message}`),
    );
  }, [props.open]);

  async function submit() {
    setBusy(true);
    try {
      await cvApi.createCheckIn({
        groupId: groupId || null,
        latitude: parseFloat(lat),
        longitude: parseFloat(lon),
        notes,
      });
      setGroupId(''); setLat(''); setLon(''); setNotes('');
      props.onCreated();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to record check-in.');
    } finally { setBusy(false); }
  }

  const valid = !Number.isNaN(parseFloat(lat)) && !Number.isNaN(parseFloat(lon));
  return (
    <Dialog open={props.open} onClose={props.onClose} fullWidth maxWidth="xs">
      <DialogTitle>Check in here</DialogTitle>
      <DialogContent>
        <Stack gap={2} mt={1}>
          {error && <Alert severity="warning">{error}</Alert>}
          <TextField
            select label="Group (optional)" value={groupId}
            onChange={(e) => setGroupId(e.target.value)}
          >
            <MenuItem value="">No group</MenuItem>
            {props.groups.map((g) => <MenuItem key={g.id} value={g.id}>{g.name}</MenuItem>)}
          </TextField>
          <Stack direction="row" gap={1}>
            <TextField label="Latitude" value={lat} onChange={(e) => setLat(e.target.value)} fullWidth />
            <TextField label="Longitude" value={lon} onChange={(e) => setLon(e.target.value)} fullWidth />
          </Stack>
          <TextField label="Notes" value={notes} onChange={(e) => setNotes(e.target.value)} fullWidth multiline minRows={2} />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        <Button variant="contained" disabled={busy || !valid} onClick={submit}>Check in</Button>
      </DialogActions>
    </Dialog>
  );
}
