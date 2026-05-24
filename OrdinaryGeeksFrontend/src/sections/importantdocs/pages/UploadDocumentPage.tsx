import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Alert, Box, Button, Card, CardActions, CardContent, Checkbox, FormControlLabel,
  IconButton, Stack, TextField, ToggleButton, ToggleButtonGroup, Typography,
} from '@mui/material';
import CameraAltIcon from '@mui/icons-material/CameraAlt';
import UploadFileIcon from '@mui/icons-material/UploadFile';
import ReplayIcon from '@mui/icons-material/Replay';
import CloseIcon from '@mui/icons-material/Close';
import { importantDocsApi } from '../api';

type Source = 'file' | 'webcam';

export function UploadDocumentPage() {
  const navigate = useNavigate();
  const [source, setSource] = useState<Source>('file');
  const [picked, setPicked] = useState<{ blob: Blob; fileName: string; contentType: string; previewUrl: string } | null>(null);
  const [description, setDescription] = useState('');
  const [setPassword, setSetPassword] = useState(false);
  const [password, setPassword2] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  function onPicked(blob: Blob, fileName: string, contentType: string) {
    if (picked) URL.revokeObjectURL(picked.previewUrl);
    setPicked({
      blob,
      fileName,
      contentType,
      previewUrl: URL.createObjectURL(blob),
    });
  }

  function clearPicked() {
    if (picked) URL.revokeObjectURL(picked.previewUrl);
    setPicked(null);
  }

  async function onSave() {
    if (!picked) { setError('Pick or capture a document first.'); return; }
    if (!description.trim()) { setError('Description is required.'); return; }
    if (setPassword && !password) { setError('Enter a password or uncheck the box.'); return; }
    setBusy(true);
    setError(null);
    try {
      await importantDocsApi.upload(
        picked.blob,
        picked.fileName,
        description.trim(),
        setPassword ? password : undefined,
      );
      navigate('..');
    } catch (e) {
      setError((e as Error).message);
      setBusy(false);
    }
  }

  return (
    <Box>
      <Typography variant="h5" gutterBottom>Add document</Typography>

      <Card variant="outlined" sx={{ mb: 2 }}>
        <CardContent>
          <ToggleButtonGroup
            value={source}
            exclusive
            onChange={(_, v) => v && setSource(v)}
            size="small"
            sx={{ mb: 2 }}
          >
            <ToggleButton value="file"><UploadFileIcon fontSize="small" sx={{ mr: 1 }} /> Upload file</ToggleButton>
            <ToggleButton value="webcam"><CameraAltIcon fontSize="small" sx={{ mr: 1 }} /> Use webcam</ToggleButton>
          </ToggleButtonGroup>

          {picked ? (
            <PickedPreview
              previewUrl={picked.previewUrl}
              fileName={picked.fileName}
              contentType={picked.contentType}
              sizeBytes={picked.blob.size}
              onReplace={clearPicked}
            />
          ) : source === 'file' ? (
            <FilePicker onPicked={onPicked} />
          ) : (
            <WebcamCapture onCaptured={onPicked} />
          )}
        </CardContent>
      </Card>

      <Card variant="outlined" sx={{ mb: 2 }}>
        <CardContent>
          <TextField
            label="Description / business reason"
            placeholder="e.g. client lunch with Acme, NDA signed 2026-03"
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            multiline
            minRows={2}
            fullWidth
            sx={{ mb: 2 }}
          />
          <FormControlLabel
            control={<Checkbox checked={setPassword} onChange={(e) => setSetPassword(e.target.checked)} />}
            label="Protect with a password (required to view this document)"
          />
          {setPassword && (
            <TextField
              type="password"
              label="Document password"
              value={password}
              onChange={(e) => setPassword2(e.target.value)}
              fullWidth
              sx={{ mt: 1 }}
            />
          )}
        </CardContent>
        <CardActions sx={{ justifyContent: 'flex-end', px: 2, pb: 2 }}>
          <Button onClick={() => navigate('..')} disabled={busy}>Cancel</Button>
          <Button variant="contained" onClick={onSave} disabled={busy || !picked}>
            {busy ? 'Saving…' : 'Save document'}
          </Button>
        </CardActions>
      </Card>

      {error && <Alert severity="error">{error}</Alert>}
    </Box>
  );
}

function FilePicker({ onPicked }: { onPicked: (blob: Blob, name: string, type: string) => void }) {
  const ref = useRef<HTMLInputElement | null>(null);
  return (
    <Box>
      <Button
        variant="outlined"
        size="large"
        startIcon={<UploadFileIcon />}
        onClick={() => ref.current?.click()}
      >
        Choose file
      </Button>
      <Typography variant="body2" color="text.secondary" mt={1}>
        Any image (JPG/PNG/HEIC/WebP) or PDF. The file is encrypted before it leaves the API.
      </Typography>
      <input
        ref={ref}
        type="file"
        accept="image/*,application/pdf"
        style={{ display: 'none' }}
        onChange={(e) => {
          const f = e.target.files?.[0];
          e.target.value = '';
          if (f) onPicked(f, f.name, f.type || 'application/octet-stream');
        }}
      />
    </Box>
  );
}

function WebcamCapture({ onCaptured }: { onCaptured: (blob: Blob, name: string, type: string) => void }) {
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const streamRef = useRef<MediaStream | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [running, setRunning] = useState(false);

  useEffect(() => () => stopStream(), []);

  async function start() {
    setError(null);
    try {
      const stream = await navigator.mediaDevices.getUserMedia({
        video: { facingMode: 'environment', width: { ideal: 1920 }, height: { ideal: 1080 } },
        audio: false,
      });
      streamRef.current = stream;
      if (videoRef.current) videoRef.current.srcObject = stream;
      setRunning(true);
    } catch (e) {
      setError((e as Error).message);
    }
  }

  function stopStream() {
    streamRef.current?.getTracks().forEach((t) => t.stop());
    streamRef.current = null;
    setRunning(false);
  }

  async function snap() {
    const v = videoRef.current;
    if (!v) return;
    const w = v.videoWidth, h = v.videoHeight;
    const canvas = document.createElement('canvas');
    canvas.width = w; canvas.height = h;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;
    ctx.drawImage(v, 0, 0, w, h);
    const blob = await new Promise<Blob | null>((res) => canvas.toBlob(res, 'image/jpeg', 0.9));
    if (!blob) {
      setError('Failed to capture frame.');
      return;
    }
    stopStream();
    const stamp = new Date().toISOString().replace(/[:.]/g, '-');
    onCaptured(blob, `capture-${stamp}.jpg`, 'image/jpeg');
  }

  return (
    <Box>
      {error && <Alert severity="error" sx={{ mb: 1 }}>{error}</Alert>}
      <Box
        sx={{
          width: '100%',
          aspectRatio: '4 / 3',
          background: '#000',
          borderRadius: 1,
          overflow: 'hidden',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
        }}
      >
        <video
          ref={videoRef}
          autoPlay
          playsInline
          muted
          style={{ width: '100%', height: '100%', objectFit: 'contain', display: running ? 'block' : 'none' }}
        />
        {!running && (
          <Typography color="white" sx={{ opacity: 0.7 }}>Webcam preview</Typography>
        )}
      </Box>
      <Stack direction="row" spacing={1} mt={1}>
        {!running ? (
          <Button variant="outlined" onClick={start} startIcon={<CameraAltIcon />}>Start camera</Button>
        ) : (
          <>
            <Button variant="contained" onClick={snap} startIcon={<CameraAltIcon />}>Capture</Button>
            <Button onClick={stopStream}>Stop</Button>
          </>
        )}
      </Stack>
    </Box>
  );
}

function PickedPreview({
  previewUrl, fileName, contentType, sizeBytes, onReplace,
}: {
  previewUrl: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  onReplace: () => void;
}) {
  const isImage = contentType.startsWith('image/');
  return (
    <Box>
      <Box
        sx={{
          width: '100%',
          maxHeight: 360,
          borderRadius: 1,
          overflow: 'hidden',
          background: '#0001',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
        }}
      >
        {isImage ? (
          <img src={previewUrl} alt={fileName} style={{ maxWidth: '100%', maxHeight: 360 }} />
        ) : (
          <Stack alignItems="center" spacing={1} p={4}>
            <Typography variant="h2">📄</Typography>
            <Typography>{fileName}</Typography>
          </Stack>
        )}
      </Box>
      <Stack direction="row" alignItems="center" spacing={1} mt={1}>
        <Typography variant="body2" color="text.secondary" sx={{ flexGrow: 1 }}>
          {fileName} · {contentType} · {(sizeBytes / 1024).toFixed(1)} KB
        </Typography>
        <IconButton onClick={onReplace} title="Replace"><ReplayIcon /></IconButton>
        <IconButton onClick={onReplace} title="Clear"><CloseIcon /></IconButton>
      </Stack>
    </Box>
  );
}
