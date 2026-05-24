import { useCallback, useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import axios from 'axios';
import {
  Alert, Box, Button, Card, CardContent, Chip, CircularProgress, IconButton, Stack,
  TextField, Typography,
} from '@mui/material';
import LockIcon from '@mui/icons-material/Lock';
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline';
import EditOutlinedIcon from '@mui/icons-material/EditOutlined';
import DownloadIcon from '@mui/icons-material/Download';
import { importantDocsApi, type DocumentSummary } from '../api';

export function ViewDocumentPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const docId = id ? parseInt(id, 10) : NaN;

  const [doc, setDoc] = useState<DocumentSummary | null>(null);
  const [content, setContent] = useState<{ url: string; type: string; blob: Blob } | null>(null);
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [editing, setEditing] = useState(false);
  const [editText, setEditText] = useState('');

  const refresh = useCallback(async () => {
    if (Number.isNaN(docId)) return;
    try {
      const d = await importantDocsApi.getOne(docId);
      setDoc(d);
      setEditText(d.description);
    } catch (e) {
      setError((e as Error).message);
    }
  }, [docId]);

  useEffect(() => { refresh(); }, [refresh]);

  // Auto-load content when no password is required.
  useEffect(() => {
    if (!doc || doc.hasPassword || content) return;
    void load(undefined);
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [doc]);

  // Revoke any object URL we created when the component unmounts.
  useEffect(() => () => { if (content) URL.revokeObjectURL(content.url); }, [content]);

  async function load(pw: string | undefined) {
    if (!doc) return;
    setBusy(true);
    setError(null);
    try {
      const { blob, contentType } = await importantDocsApi.download(doc.id, pw);
      const url = URL.createObjectURL(blob);
      setContent({ url, type: contentType, blob });
    } catch (e) {
      if (axios.isAxiosError(e) && e.response?.status === 401) {
        setError('Wrong password. Try again.');
      } else {
        setError((e as Error).message);
      }
    } finally {
      setBusy(false);
    }
  }

  async function saveDescription() {
    if (!doc) return;
    try {
      const updated = await importantDocsApi.updateDescription(doc.id, editText.trim());
      setDoc(updated);
      setEditing(false);
    } catch (e) {
      setError((e as Error).message);
    }
  }

  async function onDelete() {
    if (!doc) return;
    if (!confirm('Delete this document? This removes it from cloud storage and cannot be undone.')) return;
    try {
      await importantDocsApi.remove(doc.id);
      navigate('..');
    } catch (e) {
      setError((e as Error).message);
    }
  }

  function onDownload() {
    if (!content || !doc) return;
    const a = document.createElement('a');
    a.href = content.url;
    a.download = doc.fileName ?? `document-${doc.id}`;
    document.body.appendChild(a);
    a.click();
    a.remove();
  }

  if (Number.isNaN(docId)) return <Alert severity="error">Invalid document id.</Alert>;
  if (!doc) return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;

  return (
    <Box>
      <Card variant="outlined" sx={{ mb: 2 }}>
        <CardContent>
          <Stack direction="row" alignItems="center" spacing={1}>
            <Typography variant="subtitle2" color="text.secondary" sx={{ flexGrow: 1 }}>
              Business reason
            </Typography>
            {doc.hasPassword && (
              <Chip icon={<LockIcon />} label="Protected" color="warning" size="small" />
            )}
            <IconButton onClick={() => setEditing((v) => !v)} title="Edit"><EditOutlinedIcon /></IconButton>
            <IconButton onClick={onDelete} title="Delete"><DeleteOutlineIcon /></IconButton>
          </Stack>
          {editing ? (
            <Stack direction="row" spacing={1} mt={1}>
              <TextField
                value={editText}
                onChange={(e) => setEditText(e.target.value)}
                multiline
                fullWidth
                minRows={2}
              />
              <Stack spacing={1}>
                <Button variant="contained" onClick={saveDescription}>Save</Button>
                <Button onClick={() => { setEditing(false); setEditText(doc.description); }}>Cancel</Button>
              </Stack>
            </Stack>
          ) : (
            <Typography mt={1}>{doc.description}</Typography>
          )}
          <Typography variant="caption" color="text.secondary" display="block" mt={1}>
            Saved {new Date(doc.createdAt).toLocaleString()} · {doc.contentType}
          </Typography>
        </CardContent>
      </Card>

      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      {doc.hasPassword && !content ? (
        <Card variant="outlined">
          <CardContent>
            <Typography variant="body1" gutterBottom>This document is protected by a password.</Typography>
            <Stack
              component="form"
              direction={{ xs: 'column', sm: 'row' }}
              spacing={1}
              onSubmit={(e) => { e.preventDefault(); void load(password); }}
            >
              <TextField
                type="password"
                label="Document password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                fullWidth
                autoFocus
              />
              <Button type="submit" variant="contained" disabled={busy || !password}>
                {busy ? 'Unlocking…' : 'Unlock'}
              </Button>
            </Stack>
          </CardContent>
        </Card>
      ) : busy ? (
        <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>
      ) : content ? (
        <ContentDisplay url={content.url} contentType={content.type} onDownload={onDownload} />
      ) : null}
    </Box>
  );
}

function ContentDisplay({
  url, contentType, onDownload,
}: {
  url: string;
  contentType: string;
  onDownload: () => void;
}) {
  const isImage = contentType.startsWith('image/');
  const isPdf = contentType === 'application/pdf';
  return (
    <Card variant="outlined">
      <CardContent>
        {isImage ? (
          <Box
            sx={{
              width: '100%',
              display: 'flex',
              justifyContent: 'center',
              background: '#0001',
              borderRadius: 1,
              p: 1,
            }}
          >
            <img src={url} alt="document" style={{ maxWidth: '100%', maxHeight: '70vh' }} />
          </Box>
        ) : isPdf ? (
          <Box sx={{ width: '100%', height: '70vh' }}>
            <iframe src={url} title="document" style={{ width: '100%', height: '100%', border: 0 }} />
          </Box>
        ) : (
          <Typography>Preview not available — download to view.</Typography>
        )}
        <Stack direction="row" justifyContent="flex-end" mt={2}>
          <Button variant="outlined" startIcon={<DownloadIcon />} onClick={onDownload}>
            Download
          </Button>
        </Stack>
      </CardContent>
    </Card>
  );
}
