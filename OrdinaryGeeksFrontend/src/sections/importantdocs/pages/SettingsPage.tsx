import { useState } from 'react';
import {
  Alert, Box, Button, Card, CardContent, Divider, Stack, TextField, Typography,
} from '@mui/material';
import { useAppLockStore } from '../appLockStore';

export function SettingsPage() {
  const hasPin = useAppLockStore((s) => s.hasPin);
  const setPin = useAppLockStore((s) => s.setPin);
  const clearPin = useAppLockStore((s) => s.clearPin);

  const [newPin, setNewPin] = useState('');
  const [confirmPin, setConfirmPin] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [savedNote, setSavedNote] = useState<string | null>(null);

  async function onSetPin() {
    setError(null);
    setSavedNote(null);
    if (newPin.length < 4 || newPin.length > 6) {
      setError('PIN must be 4 to 6 digits.');
      return;
    }
    if (!/^\d+$/.test(newPin)) {
      setError('PIN must be digits only.');
      return;
    }
    if (newPin !== confirmPin) {
      setError('PINs do not match.');
      return;
    }
    await setPin(newPin);
    setNewPin('');
    setConfirmPin('');
    setSavedNote('PIN saved on this device.');
  }

  function onRemovePin() {
    if (!window.confirm('Remove the PIN? The Important Documents section will be unlocked by default.')) return;
    clearPin();
    setSavedNote('PIN removed.');
  }

  return (
    <Box>
      <Typography variant="h5" gutterBottom>Settings</Typography>

      <Card variant="outlined" sx={{ mb: 2 }}>
        <CardContent>
          <Typography variant="h6" gutterBottom>Section PIN</Typography>
          <Typography variant="body2" color="text.secondary" mb={2}>
            A PIN re-locks this section every time the tab refreshes. Stored as a salted SHA-256
            hash in this browser only — it doesn't sync to other devices. Per-document passwords
            are separate and live on the server.
          </Typography>

          {error && <Alert severity="error" sx={{ mb: 1 }}>{error}</Alert>}
          {savedNote && <Alert severity="success" sx={{ mb: 1 }}>{savedNote}</Alert>}

          <Stack spacing={1.5}>
            <TextField
              type="password"
              inputMode="numeric"
              label="New PIN (4-6 digits)"
              value={newPin}
              onChange={(e) => setNewPin(e.target.value)}
              size="small"
            />
            <TextField
              type="password"
              inputMode="numeric"
              label="Confirm PIN"
              value={confirmPin}
              onChange={(e) => setConfirmPin(e.target.value)}
              size="small"
            />
            <Stack direction="row" spacing={1}>
              <Button variant="contained" onClick={onSetPin}>
                {hasPin ? 'Change PIN' : 'Set PIN'}
              </Button>
              {hasPin && (
                <Button variant="outlined" color="warning" onClick={onRemovePin}>
                  Remove PIN
                </Button>
              )}
            </Stack>
          </Stack>
          <Divider sx={{ my: 2 }} />
          <Typography variant="caption" color="text.secondary">
            Current state: {hasPin ? 'PIN is set' : 'No PIN — section is always unlocked on this device'}
          </Typography>
        </CardContent>
      </Card>
    </Box>
  );
}
