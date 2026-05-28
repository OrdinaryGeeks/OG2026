import { useCallback, useEffect, useRef, useState } from 'react';
import {
  Alert, Box, Button, Card, CardMedia, Chip, CircularProgress, Dialog, DialogActions,
  DialogContent, DialogTitle, ImageList, ImageListItem, ImageListItemBar,
  MenuItem, Stack, TextField, Typography,
} from '@mui/material';
import { progressPhotosApi, uploadProgressPhoto, type ProgressPhoto } from '../api/progressPhotos';

const POSE_OPTIONS = ['front', 'side', 'back'] as const;

export function ProgressPhotosPage() {
  const [photos, setPhotos] = useState<ProgressPhoto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [filter, setFilter] = useState<string>('');
  const [uploading, setUploading] = useState(false);
  const [editing, setEditing] = useState<ProgressPhoto | null>(null);
  const fileInput = useRef<HTMLInputElement | null>(null);

  const refresh = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const rows = await progressPhotosApi.list(filter || undefined);
      setPhotos(rows);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [filter]);

  useEffect(() => { refresh(); }, [refresh]);

  async function onFilePicked(ev: React.ChangeEvent<HTMLInputElement>) {
    const file = ev.target.files?.[0];
    ev.target.value = '';
    if (!file) return;
    setUploading(true);
    setError(null);
    try {
      await uploadProgressPhoto(file, { capturedAt: new Date().toISOString() });
      await refresh();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setUploading(false);
    }
  }

  async function onDelete(id: number) {
    if (!confirm('Delete this progress photo? This removes it from cloud storage too.')) return;
    try {
      await progressPhotosApi.remove(id);
      setPhotos((cur) => cur.filter((p) => p.progressPhotoId !== id));
    } catch (e) {
      setError((e as Error).message);
    }
  }

  return (
    <Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center" mb={2} flexWrap="wrap" gap={1}>
        <Typography variant="h5">Progress Photos</Typography>
        <Stack direction="row" gap={1} alignItems="center">
          <Chip
            label="All"
            color={filter === '' ? 'primary' : 'default'}
            onClick={() => setFilter('')}
            size="small"
          />
          {POSE_OPTIONS.map((p) => (
            <Chip
              key={p}
              label={p}
              color={filter === p ? 'primary' : 'default'}
              onClick={() => setFilter(p)}
              size="small"
              sx={{ textTransform: 'capitalize' }}
            />
          ))}
          <input
            ref={fileInput}
            type="file"
            accept="image/*"
            onChange={onFilePicked}
            style={{ display: 'none' }}
          />
          <Button variant="contained" disabled={uploading} onClick={() => fileInput.current?.click()}>
            {uploading ? 'Uploading…' : 'Upload'}
          </Button>
        </Stack>
      </Stack>

      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      {loading ? (
        <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>
      ) : photos.length === 0 ? (
        <Typography color="text.secondary">
          No progress photos yet. Upload from the Transformative Life mobile app or use the button above.
        </Typography>
      ) : (
        <ImageList cols={3} gap={12}>
          {photos.map((p) => (
            <ImageListItem key={p.progressPhotoId} sx={{ cursor: 'pointer' }} onClick={() => setEditing(p)}>
              <img src={p.viewUrl} alt={p.pose ?? 'progress photo'} loading="lazy" />
              <ImageListItemBar
                title={p.pose ? p.pose.charAt(0).toUpperCase() + p.pose.slice(1) : 'Untagged'}
                subtitle={
                  p.bodyweightLbs != null
                    ? `${p.bodyweightLbs} lbs · ${formatDate(p.capturedAt ?? p.createdAt)}`
                    : formatDate(p.capturedAt ?? p.createdAt)
                }
              />
            </ImageListItem>
          ))}
        </ImageList>
      )}

      {editing && (
        <EditDialog
          photo={editing}
          onClose={() => setEditing(null)}
          onSaved={(updated) => {
            setPhotos((cur) => cur.map((p) => (p.progressPhotoId === updated.progressPhotoId ? updated : p)));
            setEditing(null);
          }}
          onDelete={() => {
            onDelete(editing.progressPhotoId);
            setEditing(null);
          }}
        />
      )}
    </Box>
  );
}

function formatDate(iso: string) {
  return new Date(iso).toLocaleDateString();
}

interface EditDialogProps {
  photo: ProgressPhoto;
  onClose(): void;
  onSaved(updated: ProgressPhoto): void;
  onDelete(): void;
}

function EditDialog({ photo, onClose, onSaved, onDelete }: EditDialogProps) {
  const [pose, setPose] = useState(photo.pose ?? '');
  const [bodyweight, setBodyweight] = useState(photo.bodyweightLbs?.toString() ?? '');
  const [notes, setNotes] = useState(photo.notes ?? '');
  const [saving, setSaving] = useState(false);
  const [err, setErr] = useState<string | null>(null);

  async function save() {
    setSaving(true);
    setErr(null);
    try {
      const updated = await progressPhotosApi.update(photo.progressPhotoId, {
        pose: pose || undefined,
        bodyweightLbs: bodyweight ? Number(bodyweight) : undefined,
        notes: notes || undefined,
      });
      onSaved(updated);
    } catch (e) {
      setErr((e as Error).message);
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Edit progress photo</DialogTitle>
      <DialogContent>
        <Card sx={{ mb: 2 }}>
          <CardMedia component="img" image={photo.viewUrl} alt="progress" sx={{ maxHeight: 400, objectFit: 'contain' }} />
        </Card>
        <Stack spacing={2}>
          <TextField select label="Pose" value={pose} onChange={(e) => setPose(e.target.value)} fullWidth>
            <MenuItem value="">(none)</MenuItem>
            {POSE_OPTIONS.map((p) => (
              <MenuItem key={p} value={p}>{p}</MenuItem>
            ))}
          </TextField>
          <TextField
            label="Bodyweight (lbs)"
            type="number"
            value={bodyweight}
            onChange={(e) => setBodyweight(e.target.value)}
            fullWidth
          />
          <TextField label="Notes" multiline minRows={2} value={notes} onChange={(e) => setNotes(e.target.value)} fullWidth />
          {err && <Alert severity="error">{err}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button color="error" onClick={onDelete}>Delete</Button>
        <Box sx={{ flexGrow: 1 }} />
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" disabled={saving} onClick={save}>{saving ? 'Saving…' : 'Save'}</Button>
      </DialogActions>
    </Dialog>
  );
}
