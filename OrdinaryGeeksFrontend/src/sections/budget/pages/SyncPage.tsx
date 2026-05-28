import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Chip, Divider, IconButton, LinearProgress, Paper, Stack,
  TextField, Typography, List, ListItem, ListItemText, ListItemSecondaryAction,
} from '@mui/material';
import CloudUploadIcon from '@mui/icons-material/CloudUpload';
import CloudDownloadIcon from '@mui/icons-material/CloudDownload';
import CloudOffIcon from '@mui/icons-material/CloudOff';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckIcon from '@mui/icons-material/Check';
import RefreshIcon from '@mui/icons-material/Refresh';
import LogoutIcon from '@mui/icons-material/Logout';
import {
  useBudgetSyncStore, saveToCloud, loadFromCloud, deleteCloudData,
  downloadEncryptedBackup, importEncryptedBackup,
} from '../sync/cloudSync';
import {
  listCaptures, getCapture, applyCapture, discardCapture, clearAllCaptures,
  type CaptureSummary,
} from '../api/client';
import { useBudgetStore } from '../store/budgetStore';
import { decryptWithPassword, fromBase64 } from '../sync/crypto';
import { applyState, type AppStateSnapshot } from '../lib/state-transfer';

// Architecture doc §2.2: "Auth flows through useAuthStore — don't introduce
// a per-section auth store." This import path matches the shared store.
import { useAuthStore } from '../../../auth/authStore';

export function SyncPage() {
  // Auth from the shared store
  const user      = useAuthStore(s => s.user);
  const logout    = useAuthStore(s => s.clear);
  const isLoggedIn = !!user;

  // Sync state from this section's store
  const password    = useBudgetSyncStore(s => s.password);
  const setPassword = useBudgetSyncStore(s => s.setPassword);
  const status      = useBudgetSyncStore(s => s.status);
  const message     = useBudgetSyncStore(s => s.message);
  const setStatus   = useBudgetSyncStore(s => s.setStatus);

  const reloadStore = useBudgetStore(s => s.reloadFromStorage);

  const [resumePw, setResumePw] = useState('');
  const [backupPw, setBackupPw] = useState('');
  const [importFile, setImportFile] = useState<File | null>(null);
  const [importPw, setImportPw] = useState('');
  const [busy, setBusy] = useState(false);

  // Captures (mobile queue)
  const [captures, setCaptures] = useState<CaptureSummary[]>([]);
  const [loadingCaps, setLoadingCaps] = useState(false);

  const refreshCaptures = async () => {
    if (!isLoggedIn) return;
    setLoadingCaps(true);
    try {
      const rows = await listCaptures({ onlyUnapplied: true, limit: 50 });
      setCaptures(rows);
    } catch { /* show in status surface */ }
    finally { setLoadingCaps(false); }
  };

  useEffect(() => { if (isLoggedIn) refreshCaptures(); }, [isLoggedIn]);

  // ── Cloud ops ──
  const doSave = async () => {
    setBusy(true);
    try { await saveToCloud(); }
    catch { /* status surface */ }
    finally { setBusy(false); }
  };
  const doLoad = async () => {
    if (!confirm('Loading from the cloud will replace your current local data. Continue?')) return;
    setBusy(true);
    try {
      const res = await loadFromCloud();
      if (res.loaded) reloadStore();
    } catch { /* status */ }
    finally { setBusy(false); }
  };
  const doDelete = async () => {
    if (!confirm('This will permanently erase your data on the server. Local data is unaffected. Continue?')) return;
    setBusy(true);
    try { await deleteCloudData(); }
    catch { /* status */ }
    finally { setBusy(false); }
  };

  // ── Backup file ──
  const doBackup = async () => {
    if (backupPw.length < 10) {
      setStatus('error', 'Choose a password (10+ chars) to encrypt the backup.');
      return;
    }
    setBusy(true);
    try {
      await downloadEncryptedBackup(backupPw);
      setStatus('success', 'Backup downloaded. Keep the password — without it the file is unreadable.');
      setBackupPw('');
    } catch (e) {
      setStatus('error', (e as Error).message);
    } finally { setBusy(false); }
  };
  const doImport = async () => {
    if (!importFile)  { setStatus('error', 'Select a .btmbackup file first.'); return; }
    if (!importPw)    { setStatus('error', 'Enter the password used when the backup was created.'); return; }
    if (!confirm('Importing will replace all local data. Continue?')) return;
    setBusy(true);
    try {
      await importEncryptedBackup(importFile, importPw);
      reloadStore();
      setStatus('success', 'Backup imported.');
      setImportPw(''); setImportFile(null);
    } catch (e) {
      setStatus('error', (e as Error).message);
    } finally { setBusy(false); }
  };

  // ── Captures (mobile queue) ──
  const applyOne = async (id: string) => {
    if (!password) {
      setStatus('error', 'Enter your password first — we need it to decrypt the capture.');
      return;
    }
    setBusy(true);
    try {
      // 1. Promote on the server (snapshot table gets the encrypted blob).
      await applyCapture(id);
      // 2. Pull the new snapshot down and apply it locally.
      const cap = await getCapture(id);
      const json = await decryptWithPassword(fromBase64(cap.payload), password);
      applyState(JSON.parse(json) as AppStateSnapshot);
      reloadStore();
      setStatus('success', 'Capture applied — local data reloaded.');
      await refreshCaptures();
    } catch (e) {
      setStatus('error', (e as Error).message);
    } finally { setBusy(false); }
  };

  const discardOne = async (id: string) => {
    if (!confirm('Discard this capture without applying?')) return;
    setBusy(true);
    try { await discardCapture(id); await refreshCaptures(); }
    catch (e) { setStatus('error', (e as Error).message); }
    finally { setBusy(false); }
  };

  const clearAll = async () => {
    if (!confirm('Clear ALL queued captures? This cannot be undone.')) return;
    setBusy(true);
    try { await clearAllCaptures(); await refreshCaptures(); }
    catch (e) { setStatus('error', (e as Error).message); }
    finally { setBusy(false); }
  };

  // ── Render ──

  if (!isLoggedIn) {
    return (
      <Stack spacing={3}>
        <Typography variant="h5">Cloud Sync</Typography>
        <Alert severity="info">
          Sign in via the main app login to use cloud sync. Cloud sync stores your
          Budget data as a doubly-encrypted blob — the server cannot read your
          numbers even with a full database dump.
        </Alert>
      </Stack>
    );
  }

  return (
    <Stack spacing={3}>
      <Stack direction="row" alignItems="center" justifyContent="space-between">
        <Typography variant="h5">Cloud Sync</Typography>
        <Stack direction="row" spacing={1} alignItems="center">
          <Chip label={user.email} size="small" />
          <Button size="small" startIcon={<LogoutIcon />} onClick={logout}>Sign out</Button>
        </Stack>
      </Stack>

      {busy && <LinearProgress />}
      {status === 'error'   && <Alert severity="error">{message}</Alert>}
      {status === 'success' && <Alert severity="success" icon={<CheckIcon />}>{message}</Alert>}

      {/* Password prompt */}
      {!password && (
        <Paper sx={{ p: 2.5, backgroundColor: '#fffde7', borderColor: '#fff59d' }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>Re-enter password</Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }}>
            We don't store your password. It's needed in memory to encrypt and decrypt
            your data — re-enter it once per session.
          </Typography>
          <Stack direction="row" spacing={2}>
            <TextField type="password" label="Password" size="small" value={resumePw}
              onChange={e => setResumePw(e.target.value)} sx={{ flex: 1, maxWidth: 320 }} />
            <Button variant="contained" onClick={() => { setPassword(resumePw); setResumePw(''); }}>
              Unlock
            </Button>
          </Stack>
        </Paper>
      )}

      {/* Cloud sync controls */}
      <Paper sx={{ p: 2.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>Sync with the cloud</Typography>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
          <Button variant="contained" startIcon={<CloudUploadIcon />}
            onClick={doSave} disabled={busy || !password}>
            Save to cloud
          </Button>
          <Button variant="outlined" startIcon={<CloudDownloadIcon />}
            onClick={doLoad} disabled={busy || !password}>
            Load from cloud
          </Button>
          <Button variant="outlined" color="error" startIcon={<CloudOffIcon />}
            onClick={doDelete} disabled={busy}>
            Delete cloud copy
          </Button>
        </Stack>
      </Paper>

      {/* Captures from mobile */}
      <Paper sx={{ p: 2.5 }}>
        <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ mb: 1 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
            Pending uploads from mobile ({captures.length})
          </Typography>
          <Stack direction="row" spacing={1}>
            <IconButton size="small" onClick={refreshCaptures} disabled={loadingCaps}><RefreshIcon /></IconButton>
            {captures.length > 0 && (
              <Button size="small" color="error" onClick={clearAll}>Clear all</Button>
            )}
          </Stack>
        </Stack>
        {captures.length === 0 ? (
          <Typography color="text.secondary" variant="body2">
            Nothing queued. When the phone app does an "Upload to Web," captures appear here so you can review and apply them.
          </Typography>
        ) : (
          <List dense>
            {captures.map(c => (
              <ListItem key={c.id} divider>
                <ListItemText
                  primary={new Date(c.capturedAt).toLocaleString()}
                  secondary={`Received ${new Date(c.receivedAt).toLocaleString()}${c.source ? ` · ${c.source}` : ''}`}
                />
                <ListItemSecondaryAction>
                  <Button size="small" variant="contained" sx={{ mr: 1 }}
                    onClick={() => applyOne(c.id)} disabled={busy || !password}>
                    Apply
                  </Button>
                  <IconButton size="small" color="error" onClick={() => discardOne(c.id)}>
                    <DeleteIcon fontSize="small" />
                  </IconButton>
                </ListItemSecondaryAction>
              </ListItem>
            ))}
          </List>
        )}
      </Paper>

      <Divider>Encrypted file backup</Divider>

      {/* Backup */}
      <Paper sx={{ p: 2.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>Download encrypted backup</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }}>
          Choose any password (10+ chars). Decryption requires the same password — keep it safe.
        </Typography>
        <Stack direction="row" spacing={2}>
          <TextField type="password" label="Backup password" size="small" value={backupPw}
            onChange={e => setBackupPw(e.target.value)} sx={{ flex: 1, maxWidth: 320 }} />
          <Button variant="contained" onClick={doBackup} disabled={busy}>Download .btmbackup</Button>
        </Stack>
      </Paper>

      {/* Import */}
      <Paper sx={{ p: 2.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>Import encrypted backup</Typography>
        <Stack direction="column" spacing={1.5}>
          <Box>
            <Button component="label" variant="outlined">
              {importFile ? importFile.name : 'Choose .btmbackup file'}
              <input type="file" accept=".btmbackup,application/octet-stream" hidden
                onChange={e => setImportFile(e.target.files?.[0] ?? null)} />
            </Button>
          </Box>
          <Stack direction="row" spacing={2}>
            <TextField type="password" label="Backup password" size="small" value={importPw}
              onChange={e => setImportPw(e.target.value)} sx={{ flex: 1, maxWidth: 320 }} />
            <Button variant="contained" onClick={doImport} disabled={busy}>Import</Button>
          </Stack>
        </Stack>
      </Paper>
    </Stack>
  );
}
