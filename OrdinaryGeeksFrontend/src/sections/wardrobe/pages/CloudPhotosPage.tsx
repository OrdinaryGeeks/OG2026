import { useCallback, useEffect, useRef, useState } from 'react';
import {
  Alert, Box, Button, Card, CardMedia, CircularProgress,
  Dialog, DialogActions, DialogContent, DialogTitle, ImageList,
  ImageListItem, ImageListItemBar, Stack, TextField, Typography,
} from '@mui/material';
import { wardrobeCloudApi, uploadGarmentPhoto, type CloudGarmentPhoto } from '../cloudApi';

/// Server-stored wardrobe photos uploaded from the Wardrobe Flutter app.
/// Distinct from the localStorage-backed ClothingPage in this section.
export function CloudPhotosPage() {
  const [photos, setPhotos] = useState<CloudGarmentPhoto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);
  const [editing, setEditing] = useState<CloudGarmentPhoto | null>(null);
  const fileInput = useRef<HTMLInputElement | null>(null);

  const refresh = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const rows = await wardrobeCloudApi.list();
      setPhotos(rows);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { refresh(); }, [refresh]);

  async function onFilePicked(ev: React.ChangeEvent<HTMLInputElement>) {
    const file = ev.target.files?.[0];
    ev.target.value = '';
    if (!file) return;
    setUploading(true);
    setError(null);
    try {
      await uploadGarmentPhoto(file, {});
      await refresh();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setUploading(false);
    }
  }

  async function onDelete(id: number) {
    if (!confirm('Delete this photo? This removes it from cloud storage too.')) return;
    try {
      await wardrobeCloudApi.remove(id);
      setPhotos((cur) => cur.filter((p) => p.garmentPhotoId !== id));
    } catch (e) {
      setError((e as Error).message);
    }
  }

  return (
    <Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center" mb={2}>
        <Typography variant="h5">Cloud Photos</Typography>
        <Box>
          <input
            ref={fileInput}
            type="file"
            accept="image/*"
            onChange={onFilePicked}
            style={{ display: 'none' }}
          />
          <Button
            variant="contained"
            disabled={uploading}
            onClick={() => fileInput.current?.click()}
          >
            {uploading ? 'Uploading…' : 'Upload photo'}
          </Button>
        </Box>
      </Stack>

      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      {loading ? (
        <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>
      ) : photos.length === 0 ? (
        <Typography color="text.secondary">
          No cloud photos yet. Upload from the Wardrobe app on your phone, or use the button above.
        </Typography>
      ) : (
        <ImageList cols={3} gap={12}>
          {photos.map((p) => (
            <ImageListItem key={p.garmentPhotoId} sx={{ cursor: 'pointer' }} onClick={() => setEditing(p)}>
              <img src={p.viewUrl} alt={p.caption ?? 'wardrobe photo'} loading="lazy" />
              <ImageListItemBar
                title={p.caption ?? '(untitled)'}
                subtitle={p.category ?? new Date(p.createdAt).toLocaleDateString()}
              />
            </ImageListItem>
          ))}
        </ImageList>
      )}

      {editing && (
        <EditPhotoDialog
          photo={editing}
          onClose={() => setEditing(null)}
          onSaved={(updated) => {
            setPhotos((cur) => cur.map((p) => (p.garmentPhotoId === updated.garmentPhotoId ? updated : p)));
            setEditing(null);
          }}
          onDelete={() => {
            onDelete(editing.garmentPhotoId);
            setEditing(null);
          }}
        />
      )}
    </Box>
  );
}

interface EditDialogProps {
  photo: CloudGarmentPhoto;
  onClose(): void;
  onSaved(updated: CloudGarmentPhoto): void;
  onDelete(): void;
}

function EditPhotoDialog({ photo, onClose, onSaved, onDelete }: EditDialogProps) {
  const [caption, setCaption] = useState(photo.caption ?? '');
  const [category, setCategory] = useState(photo.category ?? '');
  const [saving, setSaving] = useState(false);
  const [err, setErr] = useState<string | null>(null);

  async function save() {
    setSaving(true);
    setErr(null);
    try {
      const updated = await wardrobeCloudApi.update(photo.garmentPhotoId, { caption, category });
      onSaved(updated);
    } catch (e) {
      setErr((e as Error).message);
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Edit photo</DialogTitle>
      <DialogContent>
        <Card sx={{ mb: 2 }}>
          <CardMedia component="img" image={photo.viewUrl} alt={caption || 'photo'} sx={{ maxHeight: 400, objectFit: 'contain' }} />
        </Card>
        <Stack spacing={2}>
          <TextField label="Caption" value={caption} onChange={(e) => setCaption(e.target.value)} fullWidth />
          <TextField label="Category" value={category} onChange={(e) => setCategory(e.target.value)} fullWidth helperText="e.g. top, shoes, jacket" />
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
