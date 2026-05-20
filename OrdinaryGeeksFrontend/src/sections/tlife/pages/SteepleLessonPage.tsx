import {
  Alert, Box, Button, Card, CardContent, Chip, CircularProgress,
  IconButton, Snackbar, Stack, TextField, Typography,
} from '@mui/material';
import { ArrowBack, CheckCircle, Save } from '@mui/icons-material';
import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { SteepleLessonDetail } from '../types';

export function SteepleLessonPage() {
  const { id = '' } = useParams<{ id: string }>();
  const nav = useNavigate();
  const [lesson, setLesson] = useState<SteepleLessonDetail | null>(null);
  const [reflection, setReflection] = useState('');
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [savedAt, setSavedAt] = useState<string | null>(null);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    api.getLesson(id)
      .then(l => {
        if (!alive) return;
        setLesson(l);
        setReflection(l.reflection ?? '');
      })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [id]);

  async function saveReflection() {
    setBusy(true); setError(null);
    try {
      const l = await api.saveReflection(id, reflection);
      setLesson(l);
      setSavedAt(new Date().toLocaleTimeString());
    } catch (e) { setError(errorMessage(e)); }
    finally { setBusy(false); }
  }

  async function markComplete() {
    setBusy(true); setError(null);
    try {
      const l = await api.completeLesson(id, reflection || undefined);
      setLesson(l);
      setSavedAt(new Date().toLocaleTimeString());
    } catch (e) { setError(errorMessage(e)); }
    finally { setBusy(false); }
  }

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }
  if (error && !lesson) {
    return <Alert severity="error">{error}</Alert>;
  }
  if (!lesson) return null;

  const completed = lesson.completedAt != null;

  return (
    <Stack spacing={3} maxWidth={760}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav(`/tlife/steeple/tracks/${lesson.trackId}`)}>
          <ArrowBack />
        </IconButton>
        <Box flexGrow={1}>
          <Typography variant="caption" color="text.secondary">
            Day {lesson.dayNumber} {completed && '· Completed'}
          </Typography>
          <Typography variant="h4" fontWeight={700}>{lesson.title}</Typography>
        </Box>
        {completed && <CheckCircle color="success" />}
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}

      {lesson.context && (
        <Typography variant="body1" color="text.secondary" sx={{ fontStyle: 'italic' }}>
          {lesson.context}
        </Typography>
      )}

      <Card variant="outlined">
        <CardContent>
          <Chip size="small" label={lesson.sourceReference} sx={{ mb: 1.5 }} />
          <Typography
            variant="body1"
            sx={{
              fontFamily: '"Lora", "Georgia", serif',
              fontSize: '1.1rem',
              lineHeight: 1.7,
              whiteSpace: 'pre-wrap',
            }}
          >
            {lesson.sourceText}
          </Typography>
        </CardContent>
      </Card>

      {lesson.practice && (
        <Card variant="outlined" sx={{ bgcolor: 'action.hover' }}>
          <CardContent>
            <Typography variant="overline" color="text.secondary">A practice</Typography>
            <Typography variant="body1">{lesson.practice}</Typography>
          </CardContent>
        </Card>
      )}

      <Box>
        <Typography variant="overline" color="text.secondary">Reflection</Typography>
        <Typography variant="body1" mb={1.5}>{lesson.reflectionPrompt}</Typography>
        <TextField
          fullWidth
          multiline
          minRows={6}
          placeholder="Write what comes up — only you will see this."
          value={reflection}
          onChange={e => setReflection(e.target.value)}
          inputProps={{ maxLength: 8000 }}
        />
        <Stack direction="row" spacing={1.5} mt={2}>
          <Button
            startIcon={<Save />}
            variant="outlined"
            onClick={saveReflection}
            disabled={busy}
          >
            Save reflection
          </Button>
          {!completed && (
            <Button
              startIcon={<CheckCircle />}
              variant="contained"
              onClick={markComplete}
              disabled={busy}
            >
              Mark complete
            </Button>
          )}
        </Stack>
      </Box>

      <Snackbar
        open={!!savedAt}
        autoHideDuration={3000}
        onClose={() => setSavedAt(null)}
        message={`Saved at ${savedAt}`}
      />
    </Stack>
  );
}
