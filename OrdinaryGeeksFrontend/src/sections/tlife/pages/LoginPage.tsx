import {
  Alert, Box, Button, Card, CardContent, CircularProgress, Link,
  Stack, TextField, Typography,
} from '@mui/material';
import { Cloud } from '@mui/icons-material';
import { FormEvent, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';
import { errorMessage } from '../api/client';

export function LoginPage() {
  const { signIn, register, baseUrl, setBaseUrl } = useAuth();
  const nav = useNavigate();

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [server, setServer] = useState(baseUrl);
  const [isRegister, setIsRegister] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      if (server.trim() && server !== baseUrl) setBaseUrl(server.trim());
      if (isRegister) {
        await register(email.trim(), password, displayName.trim() || undefined);
      } else {
        await signIn(email.trim(), password);
      }
      nav('/');
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Box
      minHeight="100vh"
      display="flex"
      alignItems="center"
      justifyContent="center"
      bgcolor="grey.100"
      p={2}
    >
      <Card sx={{ maxWidth: 420, width: '100%' }}>
        <CardContent>
          <Stack alignItems="center" spacing={1} mb={2}>
            <Cloud color="primary" sx={{ fontSize: 40 }} />
            <Typography variant="h5" fontWeight={700}>
              Transformative Life
            </Typography>
            <Typography variant="body2" color="text.secondary">
              {isRegister ? 'Create your account' : 'Sign in to your server'}
            </Typography>
          </Stack>

          <form onSubmit={submit}>
            <Stack spacing={2}>
              <TextField
                label="API Base URL"
                placeholder="https://api.yoursite.com"
                value={server}
                onChange={(e) => setServer(e.target.value)}
                fullWidth
                required
              />
              {isRegister && (
                <TextField
                  label="Display Name"
                  value={displayName}
                  onChange={(e) => setDisplayName(e.target.value)}
                  fullWidth
                />
              )}
              <TextField
                label="Email"
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                fullWidth
                required
                autoComplete="email"
              />
              <TextField
                label="Password"
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                fullWidth
                required
                inputProps={{ minLength: isRegister ? 8 : 1 }}
                autoComplete={isRegister ? 'new-password' : 'current-password'}
              />
              {error && <Alert severity="error">{error}</Alert>}
              <Button
                type="submit"
                variant="contained"
                size="large"
                disabled={busy}
                startIcon={busy ? <CircularProgress size={18} color="inherit" /> : undefined}
              >
                {isRegister ? 'Create Account' : 'Sign In'}
              </Button>
              <Box textAlign="center">
                <Link
                  component="button"
                  type="button"
                  variant="body2"
                  onClick={() => {
                    setIsRegister((v) => !v);
                    setError(null);
                  }}
                >
                  {isRegister
                    ? 'Already have an account? Sign in'
                    : "Don't have an account? Create one"}
                </Link>
              </Box>
            </Stack>
          </form>
        </CardContent>
      </Card>
    </Box>
  );
}
