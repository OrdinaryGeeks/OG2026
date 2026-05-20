import {
  Alert, Box, Button, Card, CardContent, CircularProgress, Divider,
  FormControlLabel, LinearProgress, List, ListItem, ListItemText,
  Stack, Switch, Typography,
} from '@mui/material';
import {
  CloudDownload, CloudUpload, Warning,
} from '@mui/icons-material';
import { useRef, useState } from 'react';
import { api, errorMessage } from '../api/client';
import type { FullBackup, ImportResult } from '../types';
import { useAuth } from '../contexts/AuthContext';

/**
 * One-stop backup / restore page. Exports the signed-in user's full data
 * as a downloadable JSON file and imports a JSON file produced by either
 * this app or the Flutter mobile app.
 */
export function BackupPage() {
  const { auth } = useAuth();
  const [busy, setBusy] = useState(false);
  const [stage, setStage] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<ImportResult | null>(null);
  const [overwriteExisting, setOverwriteExisting] = useState(true);
  const [replaceAll, setReplaceAll] = useState(false);
  const [previewBackup, setPreviewBackup] = useState<FullBackup | null>(null);
  const fileRef = useRef<HTMLInputElement>(null);

  const handleExport = async () => {
    setBusy(true);
    setStage('Building backup…');
    setError(null);
    setResult(null);
    try {
      const blob = await api.exportBackup();
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      const stamp = new Date().toISOString()
        .replace(/[:T]/g, '-').slice(0, 16);
      a.download =
        `transformativelife-${auth?.email ?? 'me'}-${stamp}.json`;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
      setStage('');
    }
  };

  const handlePickFile = () => fileRef.current?.click();

  const handleFile = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = ''; // reset so the same file can be picked again
    if (!file) return;
    try {
      const text = await file.text();
      const parsed = JSON.parse(text) as FullBackup;
      if (!parsed || typeof parsed !== 'object'
          || !Array.isArray(parsed.foodItems)) {
        throw new Error('Not a valid backup file.');
      }
      setPreviewBackup(parsed);
      setError(null);
      setResult(null);
    } catch (err) {
      setError(`Could not parse file: ${errorMessage(err)}`);
      setPreviewBackup(null);
    }
  };

  const handleImport = async () => {
    if (!previewBackup) return;
    if (replaceAll && !confirm(
      'Replace ALL of your existing data with this backup? '
      + 'This cannot be undone.'
    )) return;
    setBusy(true);
    setStage('Uploading…');
    setError(null);
    setResult(null);
    try {
      const r = await api.importBackup(previewBackup, {
        overwriteExisting,
        replaceAll,
      });
      setResult(r);
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
      setStage('');
    }
  };

  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="h4" fontWeight={700}>Backup & Restore</Typography>
        <Typography color="text.secondary">
          Export every food, meal, and workout you've saved on the server
          to a single JSON file, or import one back in.
        </Typography>
      </Box>

      <Card>
        <CardContent>
          <Stack spacing={2}>
            <Stack direction="row" alignItems="center" spacing={1}>
              <CloudDownload color="primary" />
              <Typography variant="h6">Export</Typography>
            </Stack>
            <Typography variant="body2" color="text.secondary">
              Downloads a complete JSON backup of your account: foods,
              workout sessions, exercises, and meals.
            </Typography>
            <Box>
              <Button
                variant="contained"
                startIcon={busy && stage.startsWith('Building')
                  ? <CircularProgress size={16} color="inherit" />
                  : <CloudDownload />}
                disabled={busy}
                onClick={handleExport}
              >
                Download Backup
              </Button>
            </Box>
          </Stack>
        </CardContent>
      </Card>

      <Card>
        <CardContent>
          <Stack spacing={2}>
            <Stack direction="row" alignItems="center" spacing={1}>
              <CloudUpload color="primary" />
              <Typography variant="h6">Import</Typography>
            </Stack>
            <Typography variant="body2" color="text.secondary">
              Upload a backup file from this site or from the mobile app.
              The file format is the same on every platform.
            </Typography>

            <FormControlLabel
              control={
                <Switch
                  checked={overwriteExisting}
                  onChange={(e) => setOverwriteExisting(e.target.checked)}
                />
              }
              label="Overwrite existing items (matched by client id)"
            />
            <FormControlLabel
              control={
                <Switch
                  color="error"
                  checked={replaceAll}
                  onChange={(e) => setReplaceAll(e.target.checked)}
                />
              }
              label={
                <Stack direction="row" alignItems="center" spacing={1}>
                  <Typography>Replace ALL my data</Typography>
                  <Warning color="error" fontSize="small" />
                </Stack>
              }
            />
            {replaceAll && (
              <Alert severity="warning">
                With "Replace ALL" enabled, every food, meal, and workout
                currently on the server will be deleted before the import
                runs. This cannot be undone.
              </Alert>
            )}

            <input
              ref={fileRef}
              type="file"
              accept="application/json,.json"
              hidden
              onChange={handleFile}
            />
            <Stack direction="row" spacing={1}>
              <Button variant="outlined" onClick={handlePickFile}
                disabled={busy}>
                Choose Backup File…
              </Button>
              {previewBackup && (
                <Button
                  variant="contained"
                  color="primary"
                  disabled={busy}
                  startIcon={busy ? <CircularProgress size={16}
                    color="inherit" /> : <CloudUpload />}
                  onClick={handleImport}
                >
                  Import {previewBackup.foodItems.length} foods,
                  {' '}{previewBackup.meals.length} meals,
                  {' '}{previewBackup.workoutSessions.length} workouts
                </Button>
              )}
            </Stack>

            {previewBackup && (
              <Card variant="outlined" sx={{ mt: 1 }}>
                <CardContent>
                  <Typography variant="subtitle2">Preview</Typography>
                  <List dense>
                    <ListItem>
                      <ListItemText primary="Source"
                        secondary={previewBackup.source ?? '–'} />
                    </ListItem>
                    <ListItem>
                      <ListItemText primary="Exported at"
                        secondary={previewBackup.exportedAt} />
                    </ListItem>
                    <ListItem>
                      <ListItemText primary="From user"
                        secondary={previewBackup.user?.email ?? '–'} />
                    </ListItem>
                    <ListItem>
                      <ListItemText primary="Foods"
                        secondary={previewBackup.foodItems.length} />
                    </ListItem>
                    <ListItem>
                      <ListItemText primary="Workout sessions"
                        secondary={previewBackup.workoutSessions.length} />
                    </ListItem>
                    <ListItem>
                      <ListItemText primary="Exercises"
                        secondary={previewBackup.exercises.length} />
                    </ListItem>
                    <ListItem>
                      <ListItemText primary="Meals"
                        secondary={previewBackup.meals.length} />
                    </ListItem>
                  </List>
                </CardContent>
              </Card>
            )}

            {busy && (
              <Box>
                <LinearProgress />
                <Typography variant="caption" color="text.secondary">
                  {stage}
                </Typography>
              </Box>
            )}
            {error && <Alert severity="error">{error}</Alert>}
            {result && (
              <Alert severity="success">
                <Typography variant="subtitle2">
                  Imported successfully.
                </Typography>
                <Typography variant="body2">
                  Foods: {result.foodItemsImported} · Workouts:{' '}
                  {result.workoutSessionsImported} · Exercises:{' '}
                  {result.exercisesImported} · Meals: {result.mealsImported}{' '}
                  · Skipped: {result.skipped}
                </Typography>
                {result.warnings.map((w, i) => (
                  <Typography key={i} variant="caption" display="block"
                    color="text.secondary">{w}</Typography>
                ))}
              </Alert>
            )}
          </Stack>
        </CardContent>
      </Card>

      <Divider />
      <Typography variant="caption" color="text.secondary">
        Tip: backups are interchangeable with the mobile app's export. You
        can take a backup here and import it on your phone, or vice versa.
      </Typography>
    </Stack>
  );
}
