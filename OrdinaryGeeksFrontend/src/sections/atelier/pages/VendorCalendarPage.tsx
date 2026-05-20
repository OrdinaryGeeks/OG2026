import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Chip, CircularProgress, Dialog, DialogActions, DialogContent,
  DialogTitle, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField,
  Typography,
} from '@mui/material';
import { useAuthStore } from '@/auth/authStore';
import { atApi, type Booking } from '../api';

/**
 * Vendor-owner-facing calendar. Lists pending + upcoming-confirmed bookings
 * for the vendor the current user owns, and exposes confirm/decline against
 * each pending row.
 *
 * <p>
 * Today this assumes one vendor per user (`profiles.atelier.vendorId` on the
 * auth store). A future multi-vendor flow would let the owner pick which
 * shop to view — the `vendorBookings` API already takes an optional
 * `vendorId` for exactly that.
 * </p>
 */
export function VendorCalendarPage() {
  const vendorId = useAuthStore((s) => s.profiles.atelier?.vendorId);

  const [bookings, setBookings] = useState<Booking[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null); // booking id currently being decided
  const [decide, setDecide] = useState<{ booking: Booking; decision: 'confirm' | 'decline' } | null>(null);

  // Initial load + reload after every successful decide.
  const reload = async () => {
    if (!vendorId) return;
    setError(null);
    try {
      const rows = await atApi.vendorBookings(vendorId);
      setBookings(rows);
    } catch (e) {
      setError((e as Error).message);
    }
  };

  useEffect(() => { void reload(); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, [vendorId]);

  if (!vendorId) {
    return (
      <Box>
        <Typography variant="h4" gutterBottom>Vendor calendar</Typography>
        <Alert severity="info">
          Your account doesn't own a vendor profile. Sign in with a vendor account to view bookings.
        </Alert>
      </Box>
    );
  }

  if (bookings === null && !error) {
    return <Box display="flex" justifyContent="center" mt={4}><CircularProgress /></Box>;
  }

  const rows = bookings ?? [];
  const pending = rows.filter((b) => b.status === 'pending');
  const upcoming = rows.filter((b) => b.status === 'confirmed' && new Date(b.endsAt) > new Date());

  return (
    <Box>
      <Typography variant="h4" gutterBottom>Vendor calendar</Typography>
      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      <Typography variant="h6" sx={{ mt: 2 }}>Pending requests ({pending.length})</Typography>
      <BookingsTable
        rows={pending}
        showDecide
        busyId={busy}
        onDecide={(b, d) => setDecide({ booking: b, decision: d })}
      />

      <Typography variant="h6" sx={{ mt: 4 }}>Upcoming confirmed ({upcoming.length})</Typography>
      <BookingsTable rows={upcoming} />

      {decide && (
        <DecideDialog
          booking={decide.booking}
          decision={decide.decision}
          onClose={() => setDecide(null)}
          onSubmit={async (vendorNote, suggestedStartsAt) => {
            setBusy(decide.booking.id);
            try {
              await atApi.decideBooking(decide.booking.id, {
                decision: decide.decision,
                vendorNote,
                suggestedStartsAt,
              });
              setDecide(null);
              await reload();
            } catch (e) {
              setError((e as Error).message);
            } finally {
              setBusy(null);
            }
          }}
        />
      )}
    </Box>
  );
}

function BookingsTable({
  rows, showDecide, busyId, onDecide,
}: {
  rows: Booking[];
  showDecide?: boolean;
  busyId?: string | null;
  onDecide?: (booking: Booking, decision: 'confirm' | 'decline') => void;
}) {
  if (rows.length === 0) {
    return <Typography color="text.secondary" sx={{ mt: 1 }}>None.</Typography>;
  }
  return (
    <Table size="small" sx={{ mt: 1 }}>
      <TableHead>
        <TableRow>
          <TableCell>When</TableCell>
          <TableCell>Service</TableCell>
          <TableCell>Status</TableCell>
          <TableCell>Note</TableCell>
          {showDecide && <TableCell align="right">Actions</TableCell>}
        </TableRow>
      </TableHead>
      <TableBody>
        {rows.map((b) => (
          <TableRow key={b.id}>
            <TableCell>{new Date(b.startsAt).toLocaleString()}</TableCell>
            <TableCell>{b.serviceName}</TableCell>
            <TableCell>
              <Chip
                size="small"
                label={b.status}
                color={b.status === 'confirmed' ? 'success' : b.status === 'pending' ? 'warning' : 'default'}
              />
            </TableCell>
            <TableCell>{b.clientNote ?? ''}</TableCell>
            {showDecide && (
              <TableCell align="right">
                <Button
                  size="small"
                  variant="outlined"
                  color="success"
                  disabled={busyId === b.id}
                  onClick={() => onDecide?.(b, 'confirm')}
                  sx={{ mr: 1 }}
                >
                  Confirm
                </Button>
                <Button
                  size="small"
                  variant="outlined"
                  color="error"
                  disabled={busyId === b.id}
                  onClick={() => onDecide?.(b, 'decline')}
                >
                  Decline
                </Button>
              </TableCell>
            )}
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}

function DecideDialog({
  booking, decision, onClose, onSubmit,
}: {
  booking: Booking;
  decision: 'confirm' | 'decline';
  onClose: () => void;
  onSubmit: (vendorNote?: string, suggestedStartsAt?: string) => Promise<void>;
}) {
  const [vendorNote, setVendorNote] = useState('');
  const [suggested, setSuggested] = useState('');     // ISO local string from datetime-local
  const [submitting, setSubmitting] = useState(false);

  return (
    <Dialog open onClose={submitting ? undefined : onClose} fullWidth maxWidth="sm">
      <DialogTitle>
        {decision === 'confirm' ? 'Confirm' : 'Decline'} booking — {booking.serviceName}
      </DialogTitle>
      <DialogContent>
        <Stack spacing={2} mt={1}>
          <Typography variant="body2" color="text.secondary">
            Currently scheduled for {new Date(booking.startsAt).toLocaleString()}.
          </Typography>
          <TextField
            label="Note to client (optional)"
            multiline
            minRows={2}
            value={vendorNote}
            onChange={(e) => setVendorNote(e.target.value)}
            disabled={submitting}
          />
          {decision === 'confirm' && (
            <TextField
              label="Counter-offer time (optional)"
              type="datetime-local"
              value={suggested}
              onChange={(e) => setSuggested(e.target.value)}
              InputLabelProps={{ shrink: true }}
              helperText="Leave blank to confirm as-is. Setting a value leaves the booking pending so the client can accept the new time."
              disabled={submitting}
            />
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button disabled={submitting} onClick={onClose}>Cancel</Button>
        <Button
          variant="contained"
          color={decision === 'confirm' ? 'success' : 'error'}
          disabled={submitting}
          onClick={async () => {
            setSubmitting(true);
            try {
              await onSubmit(
                vendorNote.trim() || undefined,
                suggested ? new Date(suggested).toISOString() : undefined,
              );
            } finally {
              setSubmitting(false);
            }
          }}
        >
          {decision === 'confirm' ? 'Confirm' : 'Decline'}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
