import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  Alert, Box, Button, Card, CardContent, Chip, Dialog, DialogActions, DialogContent,
  DialogTitle, Divider, IconButton, MenuItem, Stack, Tab, Tabs, TextField, Tooltip, Typography,
} from '@mui/material';
import ContentCopyIcon from '@mui/icons-material/ContentCopy';
import RefreshIcon from '@mui/icons-material/Refresh';
import DeleteIcon from '@mui/icons-material/DeleteOutline';
import { cvApi, type CvEvent, type CvLocation, type Group, type Membership } from '../api';

export function GroupDetailPage() {
  const { id } = useParams<{ id: string }>();
  const [group, setGroup] = useState<Group | null>(null);
  const [tab, setTab] = useState<'locations' | 'events' | 'members'>('locations');
  const [error, setError] = useState<string | null>(null);

  async function refresh() {
    if (!id) return;
    try {
      setGroup(await cvApi.getGroup(id));
      setError(null);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to load group.');
    }
  }
  useEffect(() => { refresh(); }, [id]);

  if (error) return <Alert severity="error">{error}</Alert>;
  if (!group) return <Typography color="text.secondary">Loading…</Typography>;

  const isAdmin = group.callerRole === 'admin';

  return (
    <Box>
      <Button component={Link} to=".." size="small" sx={{ mb: 1 }}>← All groups</Button>
      <Stack direction="row" gap={1} alignItems="center" mb={1}>
        <Typography variant="h5">{group.name}</Typography>
        <Chip size="small" label={group.visibility} color={group.visibility === 'public' ? 'success' : 'default'} />
        {group.callerRole && <Chip size="small" label={group.callerRole} color={group.callerRole === 'admin' ? 'primary' : 'default'} />}
      </Stack>
      <Typography variant="body2" color="text.secondary" mb={1}>{group.description}</Typography>
      {group.inviteCode && (
        <Stack direction="row" gap={1} alignItems="center" mb={2}>
          <Typography variant="caption" color="text.secondary">Invite:</Typography>
          <Chip size="small" label={group.inviteCode} />
          <Tooltip title="Copy">
            <IconButton size="small" onClick={() => navigator.clipboard.writeText(group.inviteCode ?? '')}>
              <ContentCopyIcon fontSize="small" />
            </IconButton>
          </Tooltip>
          {isAdmin && (
            <Tooltip title="Rotate (revoke any shared links)">
              <IconButton size="small" onClick={async () => { await cvApi.rotateInvite(group.id); refresh(); }}>
                <RefreshIcon fontSize="small" />
              </IconButton>
            </Tooltip>
          )}
        </Stack>
      )}
      <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ mb: 2 }}>
        <Tab value="locations" label="Locations" />
        <Tab value="events" label="Events" />
        <Tab value="members" label="Members" />
      </Tabs>
      {tab === 'locations' && <LocationsTab groupId={group.id} />}
      {tab === 'events' && <EventsTab groupId={group.id} isAdmin={isAdmin} />}
      {tab === 'members' && <MembersTab groupId={group.id} isAdmin={isAdmin} ownerId={group.ownerId} />}
    </Box>
  );
}

function LocationsTab({ groupId }: { groupId: string }) {
  const [rows, setRows] = useState<CvLocation[]>([]);
  const [open, setOpen] = useState(false);
  async function refresh() { setRows(await cvApi.listLocations(groupId)); }
  useEffect(() => { refresh(); }, [groupId]);
  return (
    <Box>
      <Stack direction="row" justifyContent="flex-end" mb={2}>
        <Button variant="contained" onClick={() => setOpen(true)}>Pin a location</Button>
      </Stack>
      {rows.length === 0 ? (
        <Typography color="text.secondary">No locations yet.</Typography>
      ) : (
        <Stack gap={1}>
          {rows.map((l) => (
            <Card key={l.id}>
              <CardContent>
                <Stack direction="row" justifyContent="space-between" alignItems="flex-start">
                  <Box>
                    <Typography variant="subtitle1">{l.name}</Typography>
                    <Typography variant="body2" color="text.secondary">{l.address}</Typography>
                    <Typography variant="caption" color="text.secondary">
                      {l.latitude.toFixed(5)}, {l.longitude.toFixed(5)}
                    </Typography>
                    {l.notes && <Typography variant="body2" mt={1}>{l.notes}</Typography>}
                  </Box>
                  <IconButton size="small" onClick={async () => { await cvApi.deleteLocation(groupId, l.id); refresh(); }}>
                    <DeleteIcon fontSize="small" />
                  </IconButton>
                </Stack>
              </CardContent>
            </Card>
          ))}
        </Stack>
      )}
      <LocationDialog
        open={open}
        onClose={() => setOpen(false)}
        onCreated={() => { refresh(); setOpen(false); }}
        groupId={groupId}
      />
    </Box>
  );
}

function LocationDialog(props: { open: boolean; onClose: () => void; onCreated: () => void; groupId: string }) {
  const [name, setName] = useState('');
  const [address, setAddress] = useState('');
  const [lat, setLat] = useState('');
  const [lon, setLon] = useState('');
  const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Reach for the browser's geolocation API so the canvasser can drop a
  // pin "right here" without typing coordinates. Permission prompt is
  // handled by the browser the first time.
  function useMyLocation() {
    if (!navigator.geolocation) {
      setError('Geolocation not available in this browser.');
      return;
    }
    navigator.geolocation.getCurrentPosition(
      (p) => {
        setLat(String(p.coords.latitude));
        setLon(String(p.coords.longitude));
      },
      (err) => setError(`Geolocation failed: ${err.message}`),
    );
  }

  async function submit() {
    setBusy(true);
    try {
      await cvApi.createLocation(props.groupId, {
        name, address,
        latitude: parseFloat(lat), longitude: parseFloat(lon),
        notes,
      });
      setName(''); setAddress(''); setLat(''); setLon(''); setNotes('');
      props.onCreated();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to pin location.');
    } finally { setBusy(false); }
  }
  const valid = name.trim() && !Number.isNaN(parseFloat(lat)) && !Number.isNaN(parseFloat(lon));
  return (
    <Dialog open={props.open} onClose={props.onClose} fullWidth maxWidth="sm">
      <DialogTitle>Pin a location</DialogTitle>
      <DialogContent>
        <Stack gap={2} mt={1}>
          {error && <Alert severity="error">{error}</Alert>}
          <TextField label="Name" value={name} onChange={(e) => setName(e.target.value)} fullWidth />
          <TextField label="Address" value={address} onChange={(e) => setAddress(e.target.value)} fullWidth />
          <Stack direction="row" gap={1}>
            <TextField label="Latitude" value={lat} onChange={(e) => setLat(e.target.value)} fullWidth />
            <TextField label="Longitude" value={lon} onChange={(e) => setLon(e.target.value)} fullWidth />
            <Button onClick={useMyLocation}>Use mine</Button>
          </Stack>
          <TextField label="Notes" value={notes} onChange={(e) => setNotes(e.target.value)} fullWidth multiline minRows={2} />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        <Button variant="contained" disabled={busy || !valid} onClick={submit}>Pin</Button>
      </DialogActions>
    </Dialog>
  );
}

function EventsTab({ groupId, isAdmin }: { groupId: string; isAdmin: boolean }) {
  const [events, setEvents] = useState<CvEvent[]>([]);
  const [locations, setLocations] = useState<CvLocation[]>([]);
  const [statusFilter, setStatusFilter] = useState<'' | 'pending' | 'approved' | 'rejected'>('');
  const [open, setOpen] = useState(false);
  async function refresh() {
    setEvents(await cvApi.listEvents(groupId, statusFilter || undefined));
  }
  useEffect(() => { refresh(); }, [groupId, statusFilter]);
  useEffect(() => { cvApi.listLocations(groupId).then(setLocations); }, [groupId]);

  return (
    <Box>
      <Stack direction="row" gap={2} mb={2} alignItems="center">
        <TextField
          select size="small" value={statusFilter} sx={{ minWidth: 160 }}
          onChange={(e) => setStatusFilter(e.target.value as 'pending' | 'approved' | 'rejected' | '')}
        >
          <MenuItem value="">{isAdmin ? 'All visible' : 'Approved only'}</MenuItem>
          <MenuItem value="approved">Approved</MenuItem>
          {isAdmin && <MenuItem value="pending">Pending</MenuItem>}
          {isAdmin && <MenuItem value="rejected">Rejected</MenuItem>}
        </TextField>
        <Box flexGrow={1} />
        <Button variant="contained" disabled={locations.length === 0} onClick={() => setOpen(true)}>
          Propose event
        </Button>
      </Stack>
      {locations.length === 0 && (
        <Alert severity="info" sx={{ mb: 2 }}>Pin at least one location before proposing an event.</Alert>
      )}
      {events.length === 0 ? (
        <Typography color="text.secondary">No events match.</Typography>
      ) : (
        <Stack gap={1}>
          {events.map((e) => <EventCard key={e.id} ev={e} isAdmin={isAdmin} onChange={refresh} groupId={groupId} />)}
        </Stack>
      )}
      <ProposeEventDialog
        open={open}
        onClose={() => setOpen(false)}
        onCreated={() => { refresh(); setOpen(false); }}
        groupId={groupId}
        locations={locations}
      />
    </Box>
  );
}

function EventCard({ ev, isAdmin, onChange, groupId }: { ev: CvEvent; isAdmin: boolean; onChange: () => void; groupId: string }) {
  const [note, setNote] = useState('');
  async function decide(decision: 'approve' | 'reject') {
    await cvApi.decideEvent(groupId, ev.id, { decision, note: note || undefined });
    setNote('');
    onChange();
  }
  return (
    <Card>
      <CardContent>
        <Stack direction="row" gap={1} alignItems="center" mb={1}>
          <Typography variant="subtitle1">{ev.title}</Typography>
          <Chip size="small" label={ev.status} color={
            ev.status === 'approved' ? 'success' : ev.status === 'rejected' ? 'default' : 'warning'
          } />
        </Stack>
        <Typography variant="caption" color="text.secondary">
          {new Date(ev.occurredAt).toLocaleString()} · {ev.locationName ?? 'Unknown location'}
        </Typography>
        {ev.description && <Typography variant="body2" mt={1}>{ev.description}</Typography>}
        {ev.decisionNote && <Typography variant="caption" color="text.secondary" display="block" mt={1}>Decision note: {ev.decisionNote}</Typography>}
        {isAdmin && ev.status === 'pending' && (
          <>
            <Divider sx={{ my: 1 }} />
            <Stack direction="row" gap={1} alignItems="center">
              <TextField
                size="small" placeholder="Decision note (optional)"
                value={note} onChange={(e) => setNote(e.target.value)} sx={{ flexGrow: 1 }}
              />
              <Button size="small" variant="contained" color="success" onClick={() => decide('approve')}>Approve</Button>
              <Button size="small" variant="outlined" onClick={() => decide('reject')}>Reject</Button>
            </Stack>
          </>
        )}
      </CardContent>
    </Card>
  );
}

function ProposeEventDialog(props: {
  open: boolean; onClose: () => void; onCreated: () => void;
  groupId: string; locations: CvLocation[];
}) {
  const [locationId, setLocationId] = useState('');
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [occurredAt, setOccurredAt] = useState(() => new Date().toISOString().slice(0, 16));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  async function submit() {
    setBusy(true);
    try {
      await cvApi.proposeEvent(props.groupId, {
        locationId,
        title, description,
        occurredAt: new Date(occurredAt).toISOString(),
      });
      setLocationId(''); setTitle(''); setDescription('');
      props.onCreated();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to propose event.');
    } finally { setBusy(false); }
  }
  return (
    <Dialog open={props.open} onClose={props.onClose} fullWidth maxWidth="sm">
      <DialogTitle>Propose event</DialogTitle>
      <DialogContent>
        <Stack gap={2} mt={1}>
          {error && <Alert severity="error">{error}</Alert>}
          <TextField select label="Location" value={locationId} onChange={(e) => setLocationId(e.target.value)}>
            {props.locations.map((l) => <MenuItem key={l.id} value={l.id}>{l.name}</MenuItem>)}
          </TextField>
          <TextField label="Title" value={title} onChange={(e) => setTitle(e.target.value)} fullWidth />
          <TextField
            label="When"
            type="datetime-local"
            InputLabelProps={{ shrink: true }}
            value={occurredAt}
            onChange={(e) => setOccurredAt(e.target.value)}
          />
          <TextField label="Description" value={description} onChange={(e) => setDescription(e.target.value)} fullWidth multiline minRows={3} />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        <Button variant="contained" disabled={busy || !title.trim() || !locationId} onClick={submit}>Propose</Button>
      </DialogActions>
    </Dialog>
  );
}

function MembersTab({ groupId, isAdmin, ownerId }: { groupId: string; isAdmin: boolean; ownerId: string }) {
  const [rows, setRows] = useState<Membership[]>([]);
  async function refresh() { setRows(await cvApi.listMembers(groupId)); }
  useEffect(() => { refresh(); }, [groupId]);
  return rows.length === 0 ? (
    <Typography color="text.secondary">No members.</Typography>
  ) : (
    <Stack gap={1}>
      {rows.map((m) => (
        <Card key={m.id}>
          <CardContent>
            <Stack direction="row" gap={1} alignItems="center">
              <Typography variant="body2" sx={{ flexGrow: 1 }}>
                {m.userId === ownerId ? `${m.userId} (owner)` : m.userId}
              </Typography>
              {isAdmin && m.userId !== ownerId ? (
                <TextField
                  select size="small" value={m.role}
                  onChange={async (e) => {
                    await cvApi.setMemberRole(groupId, m.userId, e.target.value as 'admin' | 'member');
                    refresh();
                  }}
                >
                  <MenuItem value="admin">admin</MenuItem>
                  <MenuItem value="member">member</MenuItem>
                </TextField>
              ) : (
                <Chip size="small" label={m.role} color={m.role === 'admin' ? 'primary' : 'default'} />
              )}
            </Stack>
          </CardContent>
        </Card>
      ))}
    </Stack>
  );
}
