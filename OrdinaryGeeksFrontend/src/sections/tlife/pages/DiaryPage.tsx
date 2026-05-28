import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Alert, Box, Button, Card, CardActions, CardContent, CardMedia, Checkbox, Chip,
  CircularProgress, Dialog, DialogActions, DialogContent, DialogTitle,
  FormControl, FormControlLabel, ImageList, ImageListItem, InputLabel, MenuItem,
  Select, Stack, TextField, Typography,
} from '@mui/material';
import { diaryApi, type DiaryEntry, type CreateDiaryEntryRequest } from '../api/diary';
import { progressPhotosApi, type ProgressPhoto } from '../api/progressPhotos';
import { api } from '../api/client';

interface GroupOption {
  groupId: string;
  name: string;
}

export function DiaryPage() {
  const [entries, setEntries] = useState<DiaryEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState<DiaryEntry | 'new' | null>(null);
  const [photos, setPhotos] = useState<ProgressPhoto[]>([]);
  const [groups, setGroups] = useState<GroupOption[]>([]);

  const refresh = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [rows, allPhotos, myGroups] = await Promise.all([
        diaryApi.list(),
        progressPhotosApi.list(),
        api.listGroups({ mine: true }).catch(() => []),
      ]);
      setEntries(rows);
      setPhotos(allPhotos);
      setGroups(myGroups.map((g) => ({ groupId: g.id, name: g.name })));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { refresh(); }, [refresh]);

  async function onDelete(id: number) {
    if (!confirm('Delete this diary entry?')) return;
    try {
      await diaryApi.remove(id);
      setEntries((cur) => cur.filter((e) => e.diaryEntryId !== id));
    } catch (e) {
      setError((e as Error).message);
    }
  }

  return (
    <Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center" mb={2}>
        <Typography variant="h5">Diary</Typography>
        <Button variant="contained" onClick={() => setEditing('new')}>New Entry</Button>
      </Stack>

      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      {loading ? (
        <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>
      ) : entries.length === 0 ? (
        <Typography color="text.secondary">
          No diary entries yet. Create your first one to start tracking progress over time.
        </Typography>
      ) : (
        <Stack spacing={2}>
          {entries.map((e) => (
            <DiaryEntryCard
              key={e.diaryEntryId}
              entry={e}
              groups={groups}
              onEdit={() => setEditing(e)}
              onDelete={() => onDelete(e.diaryEntryId)}
            />
          ))}
        </Stack>
      )}

      {editing && (
        <DiaryEditDialog
          initial={editing === 'new' ? null : editing}
          photos={photos}
          groups={groups}
          onClose={() => setEditing(null)}
          onSaved={async () => {
            setEditing(null);
            await refresh();
          }}
        />
      )}
    </Box>
  );
}

interface CardProps {
  entry: DiaryEntry;
  groups: GroupOption[];
  onEdit(): void;
  onDelete(): void;
}

function DiaryEntryCard({ entry, groups, onEdit, onDelete }: CardProps) {
  const groupName = useMemo(
    () => entry.sharedToGroupId ? groups.find((g) => g.groupId === entry.sharedToGroupId)?.name : null,
    [entry.sharedToGroupId, groups],
  );
  return (
    <Card>
      <CardContent>
        <Stack direction="row" justifyContent="space-between" alignItems="center" mb={1}>
          <Box>
            <Typography variant="h6">{entry.title || formatDate(entry.entryDate)}</Typography>
            {entry.title && (
              <Typography variant="body2" color="text.secondary">{formatDate(entry.entryDate)}</Typography>
            )}
          </Box>
          {groupName && <Chip label={`Shared to ${groupName}`} size="small" color="primary" />}
        </Stack>

        <Stack direction="row" spacing={2} flexWrap="wrap" mb={entry.body ? 1.5 : 0}>
          {entry.bodyweightLbs != null && <Stat label="Bodyweight" value={`${entry.bodyweightLbs} lbs`} />}
          {entry.bodyFatPct != null && <Stat label="Body fat" value={`${entry.bodyFatPct}%`} />}
          {entry.caloriesIn != null && <Stat label="Calories in" value={`${entry.caloriesIn}`} />}
          {entry.caloriesOut != null && <Stat label="Calories out" value={`${entry.caloriesOut}`} />}
          {entry.workoutsCompleted != null && <Stat label="Workouts" value={`${entry.workoutsCompleted}`} />}
        </Stack>

        {entry.body && <Typography sx={{ whiteSpace: 'pre-wrap' }}>{entry.body}</Typography>}

        {entry.photos.length > 0 && (
          <ImageList cols={Math.min(3, entry.photos.length)} gap={8} sx={{ mt: 2 }}>
            {entry.photos.map((p) => (
              <ImageListItem key={p.progressPhotoId}>
                <img src={p.viewUrl} alt={p.pose ?? 'progress'} loading="lazy" />
              </ImageListItem>
            ))}
          </ImageList>
        )}
      </CardContent>
      <CardActions>
        <Button onClick={onEdit}>Edit</Button>
        <Button color="error" onClick={onDelete}>Delete</Button>
      </CardActions>
    </Card>
  );
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <Box>
      <Typography variant="caption" color="text.secondary">{label}</Typography>
      <Typography variant="body1" fontWeight={600}>{value}</Typography>
    </Box>
  );
}

function formatDate(iso: string) {
  return new Date(iso).toLocaleDateString();
}

interface EditProps {
  initial: DiaryEntry | null;
  photos: ProgressPhoto[];
  groups: GroupOption[];
  onClose(): void;
  onSaved(): void;
}

function DiaryEditDialog({ initial, photos, groups, onClose, onSaved }: EditProps) {
  const [entryDate, setEntryDate] = useState(initial?.entryDate?.slice(0, 10) ?? new Date().toISOString().slice(0, 10));
  const [title, setTitle] = useState(initial?.title ?? '');
  const [body, setBody] = useState(initial?.body ?? '');
  const [bodyweight, setBodyweight] = useState(initial?.bodyweightLbs?.toString() ?? '');
  const [bodyFat, setBodyFat] = useState(initial?.bodyFatPct?.toString() ?? '');
  const [caloriesIn, setCaloriesIn] = useState(initial?.caloriesIn?.toString() ?? '');
  const [caloriesOut, setCaloriesOut] = useState(initial?.caloriesOut?.toString() ?? '');
  const [workouts, setWorkouts] = useState(initial?.workoutsCompleted?.toString() ?? '');
  const [selectedPhotoIds, setSelectedPhotoIds] = useState<Set<number>>(
    new Set(initial?.photos.map((p) => p.progressPhotoId) ?? []),
  );
  const [sharedToGroupId, setSharedToGroupId] = useState<string>(initial?.sharedToGroupId ?? '');
  const [saving, setSaving] = useState(false);
  const [err, setErr] = useState<string | null>(null);

  function togglePhoto(id: number) {
    setSelectedPhotoIds((cur) => {
      const next = new Set(cur);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });
  }

  async function save() {
    setSaving(true);
    setErr(null);
    try {
      const body_: CreateDiaryEntryRequest = {
        entryDate: new Date(entryDate).toISOString(),
        title: title || undefined,
        body: body || undefined,
        bodyweightLbs: bodyweight ? Number(bodyweight) : undefined,
        bodyFatPct: bodyFat ? Number(bodyFat) : undefined,
        caloriesIn: caloriesIn ? Number(caloriesIn) : undefined,
        caloriesOut: caloriesOut ? Number(caloriesOut) : undefined,
        workoutsCompleted: workouts ? Number(workouts) : undefined,
        progressPhotoIds: Array.from(selectedPhotoIds),
        sharedToGroupId: sharedToGroupId || null,
      };
      if (initial) {
        await diaryApi.update(initial.diaryEntryId, {
          ...body_,
          unshare: !sharedToGroupId && !!initial.sharedToGroupId,
        });
      } else {
        await diaryApi.create(body_);
      }
      onSaved();
    } catch (e) {
      setErr((e as Error).message);
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>{initial ? 'Edit diary entry' : 'New diary entry'}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <Stack direction="row" spacing={2}>
            <TextField type="date" label="Entry date" value={entryDate} onChange={(e) => setEntryDate(e.target.value)}
              InputLabelProps={{ shrink: true }} fullWidth />
            <TextField label="Title" value={title} onChange={(e) => setTitle(e.target.value)} fullWidth />
          </Stack>
          <TextField label="Body" multiline minRows={4} value={body} onChange={(e) => setBody(e.target.value)} fullWidth />

          <Stack direction="row" spacing={2} flexWrap="wrap">
            <TextField label="Bodyweight (lbs)" type="number" value={bodyweight}
              onChange={(e) => setBodyweight(e.target.value)} sx={{ flex: 1, minWidth: 140 }} />
            <TextField label="Body fat %" type="number" value={bodyFat}
              onChange={(e) => setBodyFat(e.target.value)} sx={{ flex: 1, minWidth: 140 }} />
            <TextField label="Calories in" type="number" value={caloriesIn}
              onChange={(e) => setCaloriesIn(e.target.value)} sx={{ flex: 1, minWidth: 140 }} />
            <TextField label="Calories out" type="number" value={caloriesOut}
              onChange={(e) => setCaloriesOut(e.target.value)} sx={{ flex: 1, minWidth: 140 }} />
            <TextField label="Workouts" type="number" value={workouts}
              onChange={(e) => setWorkouts(e.target.value)} sx={{ flex: 1, minWidth: 140 }} />
          </Stack>

          <FormControl fullWidth>
            <InputLabel>Share with group</InputLabel>
            <Select
              value={sharedToGroupId}
              label="Share with group"
              onChange={(e) => setSharedToGroupId(e.target.value)}
            >
              <MenuItem value="">(private)</MenuItem>
              {groups.map((g) => (
                <MenuItem key={g.groupId} value={g.groupId}>{g.name}</MenuItem>
              ))}
            </Select>
          </FormControl>

          <Box>
            <Typography variant="subtitle1">Illustrate with photos</Typography>
            {photos.length === 0 ? (
              <Typography variant="body2" color="text.secondary">
                No progress photos available. Upload some on the Progress Photos page first.
              </Typography>
            ) : (
              <ImageList cols={4} gap={8}>
                {photos.map((p) => (
                  <ImageListItem key={p.progressPhotoId} sx={{ cursor: 'pointer', position: 'relative' }}
                    onClick={() => togglePhoto(p.progressPhotoId)}>
                    <CardMedia component="img" image={p.viewUrl} sx={{
                      opacity: selectedPhotoIds.has(p.progressPhotoId) ? 1 : 0.5,
                      outline: selectedPhotoIds.has(p.progressPhotoId) ? '3px solid #00897B' : 'none',
                    }} />
                    <FormControlLabel
                      sx={{ position: 'absolute', top: 4, left: 4, m: 0, bgcolor: 'rgba(0,0,0,0.4)', borderRadius: 1, px: 0.5 }}
                      control={<Checkbox size="small" checked={selectedPhotoIds.has(p.progressPhotoId)}
                        sx={{ color: '#fff', '&.Mui-checked': { color: '#fff' } }} />}
                      label=""
                    />
                  </ImageListItem>
                ))}
              </ImageList>
            )}
          </Box>

          {err && <Alert severity="error">{err}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" disabled={saving} onClick={save}>{saving ? 'Saving…' : 'Save'}</Button>
      </DialogActions>
    </Dialog>
  );
}
