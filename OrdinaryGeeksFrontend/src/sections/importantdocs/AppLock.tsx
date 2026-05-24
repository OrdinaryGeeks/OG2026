import { useState } from 'react';
import { Box, Button, Card, CardContent, Stack, TextField, Typography } from '@mui/material';
import LockOutlinedIcon from '@mui/icons-material/LockOutlined';
import { useAppLockStore } from './appLockStore';

/**
 * Wraps section pages with a PIN gate. Renders children when the section
 * has no PIN or the user has already unlocked the section in this tab.
 */
export function AppLockGate({ children }: { children: React.ReactNode }) {
  const hasPin = useAppLockStore((s) => s.hasPin);
  const unlocked = useAppLockStore((s) => s.unlocked);
  const verify = useAppLockStore((s) => s.verifyPin);

  const [pin, setPin] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  if (!hasPin || unlocked) return <>{children}</>;

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    const ok = await verify(pin);
    setBusy(false);
    if (!ok) {
      setError('Wrong PIN');
      setPin('');
    }
  }

  return (
    <Box display="flex" justifyContent="center" pt={6}>
      <Card sx={{ maxWidth: 360, width: '100%' }} elevation={0} variant="outlined">
        <CardContent>
          <Stack spacing={2} alignItems="center">
            <LockOutlinedIcon fontSize="large" />
            <Typography variant="h6">Section is locked</Typography>
            <Typography variant="body2" color="text.secondary" textAlign="center">
              Enter the PIN you set on this device to view your documents.
            </Typography>
            <Box component="form" onSubmit={onSubmit} sx={{ width: '100%' }}>
              <TextField
                autoFocus
                fullWidth
                type="password"
                inputMode="numeric"
                label="PIN"
                value={pin}
                onChange={(e) => setPin(e.target.value)}
                error={error != null}
                helperText={error}
                disabled={busy}
              />
              <Button type="submit" fullWidth variant="contained" sx={{ mt: 2 }} disabled={busy || pin.length < 4}>
                Unlock
              </Button>
            </Box>
          </Stack>
        </CardContent>
      </Card>
    </Box>
  );
}
