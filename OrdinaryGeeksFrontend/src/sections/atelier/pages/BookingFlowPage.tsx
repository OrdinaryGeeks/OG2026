import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Alert, Box, Button, CircularProgress, MenuItem, TextField, Typography } from '@mui/material';
import { atApi, type Vendor } from '../api';

export function BookingFlowPage() {
  const { handle } = useParams<{ handle: string }>();
  const nav = useNavigate();
  const [vendor, setVendor] = useState<Vendor | null>(null);
  const [serviceId, setServiceId] = useState('');
  const [startsAt, setStartsAt] = useState('');
  const [note, setNote] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (handle) atApi.getVendor(handle).then((v) => { setVendor(v); setServiceId(v.services[0]?.id ?? ''); });
  }, [handle]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!vendor || !serviceId) return;
    setBusy(true);
    setError(null);
    try {
      await atApi.createBooking({ vendorId: vendor.id, serviceId, startsAt: new Date(startsAt).toISOString(), clientNote: note || undefined });
      nav('../../me/bookings');
    } catch (err: any) {
      setError(err?.response?.data?.message ?? 'Booking failed');
    } finally {
      setBusy(false);
    }
  }

  if (!vendor) return <CircularProgress />;
  return (
    <Box maxWidth={480}>
      <Typography variant="h5">Book {vendor.name}</Typography>
      <form onSubmit={submit}>
        <TextField select label="Service" value={serviceId} onChange={(e) => setServiceId(e.target.value)} fullWidth sx={{ mt: 3 }}>
          {vendor.services.map((s) => (
            <MenuItem key={s.id} value={s.id}>{s.name} — {s.durationMinutes}min</MenuItem>
          ))}
        </TextField>
        <TextField type="datetime-local" label="When" value={startsAt} onChange={(e) => setStartsAt(e.target.value)} fullWidth sx={{ mt: 3 }} InputLabelProps={{ shrink: true }} />
        <TextField label="Note (optional)" value={note} onChange={(e) => setNote(e.target.value)} fullWidth multiline rows={3} sx={{ mt: 3 }} />
        {error && <Alert severity="error" sx={{ mt: 2 }}>{error}</Alert>}
        <Button type="submit" variant="contained" sx={{ mt: 3 }} disabled={busy}>{busy ? 'Submitting…' : 'Request booking'}</Button>
      </form>
    </Box>
  );
}
