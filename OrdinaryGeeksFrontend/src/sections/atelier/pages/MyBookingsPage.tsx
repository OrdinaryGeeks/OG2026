import { useEffect, useState } from 'react';
import { Alert, Box, Card, CardContent, CircularProgress, Stack, Typography } from '@mui/material';
import { atApi, type Booking } from '../api';

export function MyBookingsPage() {
  const [bookings, setBookings] = useState<Booking[]>([]);
  const [busy, setBusy] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    atApi.myBookings()
      .then(setBookings)
      .catch((e) => setError(e?.message ?? 'Load failed'))
      .finally(() => setBusy(false));
  }, []);

  if (busy) return <CircularProgress />;
  return (
    <Box>
      <Typography variant="h4" gutterBottom>My bookings</Typography>
      {error && <Alert severity="error">{error}</Alert>}
      <Stack spacing={2}>
        {bookings.length === 0 && <Typography color="text.secondary">No bookings yet.</Typography>}
        {bookings.map((b) => (
          <Card key={b.id}>
            <CardContent>
              <Typography variant="h6">{b.vendorName} — {b.serviceName}</Typography>
              <Typography color="text.secondary">{new Date(b.startsAt).toLocaleString()}</Typography>
              <Typography variant="body2" mt={1}>Status: <strong>{b.status}</strong></Typography>
              {b.clientNote && <Typography variant="body2" mt={1}>Note: {b.clientNote}</Typography>}
            </CardContent>
          </Card>
        ))}
      </Stack>
    </Box>
  );
}
