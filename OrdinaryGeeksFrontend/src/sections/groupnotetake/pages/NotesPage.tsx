import { useEffect, useState } from 'react';
import {
  Alert, Box, Button, Card, CardContent, CardActions, Chip, Dialog,
  DialogActions, DialogContent, DialogTitle, IconButton, Stack,
  TextField, Typography,
} from '@mui/material';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/DeleteOutline';
import { notesApi } from '../api/client';
import { useGroupStore } from '../store/groupStore';
import { GroupPicker } from '../components/GroupPicker';
import { useAuthStore } from '@/auth/authStore';
import type { Note } from '../types';

export function NotesPage() {
  const groupId = useGroupStore((s) => s.activeGroupId);
  const myId = useAuthStore((s) => s.user?.id);
  const [notes, setNotes] = useState<Note[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Editor state — used for both create + edit (editing === note to edit, else null = create).
  const [editorOpen, setEditorOpen] = useState(false);
  const [editing, setEditing] = useState<Note | null>(null);
  const [className, setClassName] = useState('');
  const [title, setTitle] = useState('');
  const [body, setBody] = useState('');

  useEffect(() => {
    if (!groupId) { setNotes([]); return; }
    let cancelled = false;
    setLoading(true); setError(null);
    notesApi.list(groupId)
      .then((rows) => { if (!cancelled) setNotes(rows); })
      .catch((err) => { if (!cancelled) setError(err instanceof Error ? err.message : String(err)); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [groupId]);

  function openCreate() {
    setEditing(null); setClassName(''); setTitle(''); setBody('');
    setEditorOpen(true);
  }
  function openEdit(n: Note) {
    setEditing(n); setClassName(n.className ?? ''); setTitle(n.title); setBody(n.body);
    setEditorOpen(true);
  }

  async function handleSave() {
    if (!groupId) return;
    const payload = {
      className: className.trim() || undefined,
      title: title.trim(),
      body,
    };
    try {
      if (editing) {
        const updated = await notesApi.update(groupId, editing.id, payload);
        setNotes((rows) => rows.map((r) => r.id === updated.id ? updated : r));
      } else {
        const created = await notesApi.create(groupId, payload);
        setNotes((rows) => [created, ...rows]);
      }
      setEditorOpen(false);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : String(err));
    }
  }

  async function handleDelete(n: Note) {
    if (!groupId) return;
    if (!window.confirm(`Delete "${n.title}"?`)) return;
    await notesApi.remove(groupId, n.id);
    setNotes((rows) => rows.filter((r) => r.id !== n.id));
  }

  return (
    <Box>
      <Typography variant="h6">Notes</Typography>
      <GroupPicker />
      {!groupId ? null : (
        <Stack spacing={2}>
          <Stack direction="row" justifyContent="flex-end">
            <Button variant="contained" onClick={openCreate}>New note</Button>
          </Stack>
          {error && <Alert severity="error">{error}</Alert>}
          {loading && <Typography color="text.secondary">Loading…</Typography>}
          {!loading && notes.length === 0 && <Typography color="text.secondary">No notes yet.</Typography>}
          {notes.map((n) => {
            const isMine = n.authorId === myId;
            return (
              <Card key={n.id} variant="outlined">
                <CardContent>
                  <Stack direction="row" spacing={1} alignItems="center">
                    {n.className && <Chip size="small" label={n.className} />}
                    <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>{n.title}</Typography>
                  </Stack>
                  <Typography variant="caption" color="text.secondary">
                    {n.authorDisplayName} · {new Date(n.updatedAt).toLocaleString()}
                  </Typography>
                  <Typography variant="body2" sx={{ mt: 1, whiteSpace: 'pre-wrap' }}>{n.body}</Typography>
                </CardContent>
                {isMine && (
                  <CardActions>
                    <IconButton size="small" onClick={() => openEdit(n)} aria-label="Edit"><EditIcon fontSize="small" /></IconButton>
                    <IconButton size="small" onClick={() => handleDelete(n)} aria-label="Delete"><DeleteIcon fontSize="small" /></IconButton>
                  </CardActions>
                )}
              </Card>
            );
          })}
        </Stack>
      )}

      <Dialog open={editorOpen} onClose={() => setEditorOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>{editing ? 'Edit note' : 'New note'}</DialogTitle>
        <DialogContent>
          <TextField
            margin="normal" label="Class (optional)" fullWidth size="small"
            value={className} onChange={(e) => setClassName(e.target.value)}
          />
          <TextField
            margin="normal" label="Title" fullWidth required autoFocus
            value={title} onChange={(e) => setTitle(e.target.value)}
          />
          <TextField
            margin="normal" label="Body" fullWidth multiline minRows={6}
            value={body} onChange={(e) => setBody(e.target.value)}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setEditorOpen(false)}>Cancel</Button>
          <Button variant="contained" disabled={!title.trim()} onClick={handleSave}>Save</Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}
