import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, CircularProgress, IconButton, MenuItem, Stack, Table, TableBody,
  TableCell, TableHead, TableRow, TextField, Typography,
} from '@mui/material';
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline';
import { useAuthStore } from '@/auth/authStore';
import { atApi, type ScheduleRule, type TimeOff } from '../api';

const DAYS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

/**
 * Vendor-owner-facing schedule editor. Two cards:
 *
 * <ol>
 *   <li>Weekly rules — one row per (dayOfWeek, start/end window, slot length).
 *   A vendor can have multiple windows per day (e.g. morning + evening).</li>
 *   <li>Time off — UTC start/end ranges where the vendor is unavailable
 *   regardless of the weekly rule.</li>
 * </ol>
 *
 * Edits go straight through the API per row. Optimistic UI is avoided —
 * the server is the source of truth and the page reloads after each write
 * so concurrency conflicts surface immediately.
 */
export function VendorSchedulePage() {
  const vendorId = useAuthStore((s) => s.profiles.atelier?.vendorId);

  const [rules, setRules] = useState<ScheduleRule[] | null>(null);
  const [timeOff, setTimeOff] = useState<TimeOff[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const reload = async () => {
    if (!vendorId) return;
    setError(null);
    try {
      const [r, t] = await Promise.all([
        atApi.listRules(vendorId),
        atApi.listTimeOff(vendorId),
      ]);
      setRules(r);
      setTimeOff(t);
    } catch (e) {
      setError((e as Error).message);
    }
  };

  useEffect(() => { void reload(); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, [vendorId]);

  if (!vendorId) {
    return (
      <Box>
        <Typography variant="h4" gutterBottom>Vendor schedule editor</Typography>
        <Alert severity="info">
          Your account doesn't own a vendor profile. Sign in with a vendor account to edit a schedule.
        </Alert>
      </Box>
    );
  }

  if ((rules === null || timeOff === null) && !error) {
    return <Box display="flex" justifyContent="center" mt={4}><CircularProgress /></Box>;
  }

  return (
    <Box>
      <Typography variant="h4" gutterBottom>Vendor schedule editor</Typography>
      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      <Typography variant="h6" sx={{ mt: 2 }}>Weekly rules</Typography>
      <RulesEditor vendorId={vendorId} rules={rules ?? []} onChanged={reload} setError={setError} />

      <Typography variant="h6" sx={{ mt: 4 }}>Time off</Typography>
      <TimeOffEditor vendorId={vendorId} entries={timeOff ?? []} onChanged={reload} setError={setError} />
    </Box>
  );
}

// ─── Rules ────────────────────────────────────────────────────────────────

function RulesEditor({
  vendorId, rules, onChanged, setError,
}: {
  vendorId: string;
  rules: ScheduleRule[];
  onChanged: () => Promise<void>;
  setError: (m: string | null) => void;
}) {
  // Form state for the "add rule" row. Defaults to 9-17 on Monday, 30min slots.
  const [day, setDay] = useState(1);
  const [startMinute, setStartMinute] = useState(9 * 60);
  const [endMinute, setEndMinute] = useState(17 * 60);
  const [slotMinutes, setSlotMinutes] = useState(30);
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    setError(null);
    setBusy(true);
    try {
      await atApi.createRule(vendorId, { dayOfWeek: day, startMinute, endMinute, slotMinutes });
      await onChanged();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      {rules.length === 0
        ? <Typography color="text.secondary" sx={{ mt: 1 }}>No rules yet — the vendor has no bookable hours until at least one is added.</Typography>
        : (
          <Table size="small" sx={{ mt: 1 }}>
            <TableHead>
              <TableRow>
                <TableCell>Day</TableCell>
                <TableCell>Start</TableCell>
                <TableCell>End</TableCell>
                <TableCell>Slot</TableCell>
                <TableCell align="right" />
              </TableRow>
            </TableHead>
            <TableBody>
              {rules.map((r) => (
                <TableRow key={r.id}>
                  <TableCell>{DAYS[r.dayOfWeek] ?? r.dayOfWeek}</TableCell>
                  <TableCell>{formatMinutes(r.startMinute)}</TableCell>
                  <TableCell>{formatMinutes(r.endMinute)}</TableCell>
                  <TableCell>{r.slotMinutes} min</TableCell>
                  <TableCell align="right">
                    <IconButton
                      size="small"
                      aria-label={`Delete rule for ${DAYS[r.dayOfWeek]} ${formatMinutes(r.startMinute)}–${formatMinutes(r.endMinute)}`}
                      onClick={async () => {
                        setError(null);
                        try {
                          await atApi.deleteRule(vendorId, r.id);
                          await onChanged();
                        } catch (e) {
                          setError((e as Error).message);
                        }
                      }}
                    >
                      <DeleteOutlineIcon fontSize="small" />
                    </IconButton>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}

      <Stack direction="row" spacing={1} alignItems="center" sx={{ mt: 2 }}>
        <TextField select label="Day" value={day} size="small" onChange={(e) => setDay(Number(e.target.value))} sx={{ minWidth: 100 }}>
          {DAYS.map((d, i) => <MenuItem key={i} value={i}>{d}</MenuItem>)}
        </TextField>
        <TextField
          label="Start (HH:MM)"
          type="time"
          size="small"
          value={formatMinutes(startMinute)}
          onChange={(e) => setStartMinute(parseTime(e.target.value))}
          InputLabelProps={{ shrink: true }}
        />
        <TextField
          label="End (HH:MM)"
          type="time"
          size="small"
          value={formatMinutes(endMinute)}
          onChange={(e) => setEndMinute(parseTime(e.target.value))}
          InputLabelProps={{ shrink: true }}
        />
        <TextField
          label="Slot (min)"
          type="number"
          size="small"
          value={slotMinutes}
          onChange={(e) => setSlotMinutes(Math.max(1, Number(e.target.value) || 30))}
          sx={{ width: 100 }}
        />
        <Button variant="contained" disabled={busy || endMinute <= startMinute} onClick={submit}>
          Add rule
        </Button>
      </Stack>
    </>
  );
}

// ─── Time off ─────────────────────────────────────────────────────────────

function TimeOffEditor({
  vendorId, entries, onChanged, setError,
}: {
  vendorId: string;
  entries: TimeOff[];
  onChanged: () => Promise<void>;
  setError: (m: string | null) => void;
}) {
  const [startsAt, setStartsAt] = useState('');     // datetime-local local string
  const [endsAt, setEndsAt] = useState('');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    setError(null);
    if (!startsAt || !endsAt) { setError('Start and end are both required.'); return; }
    setBusy(true);
    try {
      await atApi.createTimeOff(vendorId, {
        startsAt: new Date(startsAt).toISOString(),
        endsAt: new Date(endsAt).toISOString(),
        reason: reason.trim() || undefined,
      });
      setStartsAt(''); setEndsAt(''); setReason('');
      await onChanged();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      {entries.length === 0
        ? <Typography color="text.secondary" sx={{ mt: 1 }}>No upcoming time off.</Typography>
        : (
          <Table size="small" sx={{ mt: 1 }}>
            <TableHead>
              <TableRow>
                <TableCell>Starts</TableCell>
                <TableCell>Ends</TableCell>
                <TableCell>Reason</TableCell>
                <TableCell align="right" />
              </TableRow>
            </TableHead>
            <TableBody>
              {entries.map((t) => (
                <TableRow key={t.id}>
                  <TableCell>{new Date(t.startsAt).toLocaleString()}</TableCell>
                  <TableCell>{new Date(t.endsAt).toLocaleString()}</TableCell>
                  <TableCell>{t.reason ?? ''}</TableCell>
                  <TableCell align="right">
                    <IconButton
                      size="small"
                      aria-label={`Delete time off starting ${new Date(t.startsAt).toLocaleString()}`}
                      onClick={async () => {
                        setError(null);
                        try {
                          await atApi.deleteTimeOff(vendorId, t.id);
                          await onChanged();
                        } catch (e) {
                          setError((e as Error).message);
                        }
                      }}
                    >
                      <DeleteOutlineIcon fontSize="small" />
                    </IconButton>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}

      <Stack direction="row" spacing={1} alignItems="center" sx={{ mt: 2 }}>
        <TextField
          label="Starts"
          type="datetime-local"
          size="small"
          value={startsAt}
          onChange={(e) => setStartsAt(e.target.value)}
          InputLabelProps={{ shrink: true }}
        />
        <TextField
          label="Ends"
          type="datetime-local"
          size="small"
          value={endsAt}
          onChange={(e) => setEndsAt(e.target.value)}
          InputLabelProps={{ shrink: true }}
        />
        <TextField
          label="Reason (optional)"
          size="small"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          sx={{ flex: 1, minWidth: 200 }}
        />
        <Button variant="contained" disabled={busy || !startsAt || !endsAt} onClick={submit}>
          Add time off
        </Button>
      </Stack>
    </>
  );
}

function formatMinutes(m: number): string {
  const h = Math.floor(m / 60);
  const mm = m % 60;
  return `${h.toString().padStart(2, '0')}:${mm.toString().padStart(2, '0')}`;
}

function parseTime(hhmm: string): number {
  const [h, m] = hhmm.split(':').map(Number);
  return (Number.isFinite(h) ? h : 0) * 60 + (Number.isFinite(m) ? m : 0);
}
