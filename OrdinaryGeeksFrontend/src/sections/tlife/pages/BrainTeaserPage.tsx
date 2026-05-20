import {
  Alert, Box, Button, Card, CardContent, Chip, CircularProgress,
  IconButton, MenuItem, Stack, TextField, Typography,
} from '@mui/material';
import {
  ArrowBack, EmojiObjects, NavigateBefore, NavigateNext,
  Replay, SentimentSatisfiedAlt, SentimentDissatisfied,
} from '@mui/icons-material';
import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { BrainTeaserDetail, BrainTeaserSummary } from '../types';

const CATEGORIES = ['', 'logic', 'lateral', 'riddle', 'math', 'trivia'];

export function BrainTeaserPage() {
  const nav = useNavigate();
  const [list, setList] = useState<BrainTeaserSummary[]>([]);
  const [idx, setIdx] = useState(0);
  const [current, setCurrent] = useState<BrainTeaserDetail | null>(null);
  const [showHint, setShowHint] = useState(false);
  const [showAnswer, setShowAnswer] = useState(false);
  const [category, setCategory] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [logged, setLogged] = useState(false);
  const startedAtRef = useRef<number>(Date.now());

  async function reload() {
    setLoading(true);
    setError(null);
    try {
      const rows = await api.listBrainTeasers({ category: category || undefined, take: 10 });
      setList(rows);
      setIdx(0);
      if (rows.length > 0) await loadAt(rows[0].id);
      else setCurrent(null);
    } catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); }
  }

  async function loadAt(id: string) {
    setShowHint(false);
    setShowAnswer(false);
    setLogged(false);
    startedAtRef.current = Date.now();
    const t = await api.getBrainTeaser(id);
    setCurrent(t);
  }

  useEffect(() => { reload(); }, [category]);

  async function revealHint() {
    if (!current) return;
    const t = await api.getBrainTeaser(current.id, { hint: true });
    setCurrent(t);
    setShowHint(true);
  }

  async function revealAnswer() {
    if (!current) return;
    const t = await api.getBrainTeaser(current.id, { hint: showHint, answer: true });
    setCurrent(t);
    setShowAnswer(true);
  }

  async function log(gotIt: boolean) {
    if (!current || logged) return;
    setLogged(true);
    try {
      await api.logBrainTeaserAttempt(current.id, {
        gotIt,
        revealedAnswer: showAnswer,
        durationMs: Date.now() - startedAtRef.current,
      });
    } catch { /* non-fatal */ }
  }

  async function go(delta: number) {
    if (list.length === 0) return;
    const nextIdx = (idx + delta + list.length) % list.length;
    setIdx(nextIdx);
    await loadAt(list[nextIdx].id);
  }

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }

  return (
    <Stack spacing={2} maxWidth={620}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav('/tlife/mind')}><ArrowBack /></IconButton>
        <Box flexGrow={1}>
          <Stack direction="row" alignItems="center" spacing={1}>
            <EmojiObjects color="warning" />
            <Typography variant="h5" fontWeight={700}>Brain Teasers</Typography>
          </Stack>
        </Box>
        <Button startIcon={<Replay />} onClick={reload}>Reshuffle</Button>
      </Stack>

      <TextField
        size="small" select label="Category"
        value={category} onChange={e => setCategory(e.target.value)}
        sx={{ maxWidth: 200 }}
      >
        {CATEGORIES.map(c =>
          <MenuItem key={c} value={c}>{c || 'All'}</MenuItem>
        )}
      </TextField>

      {error && <Alert severity="error">{error}</Alert>}

      {list.length === 0 ? (
        <Typography color="text.secondary">No teasers match that filter.</Typography>
      ) : current && (
        <Card variant="outlined">
          <CardContent>
            <Stack direction="row" alignItems="center" spacing={1} mb={1}>
              <Chip size="small" label={current.category} />
              <Chip size="small" variant="outlined"
                label={`Difficulty ${'★'.repeat(current.difficulty)}${'☆'.repeat(5 - current.difficulty)}`} />
              <Box flexGrow={1} />
              <Typography variant="caption" color="text.secondary">
                {idx + 1} of {list.length}
              </Typography>
            </Stack>

            <Typography variant="body1" sx={{ fontSize: '1.1rem', lineHeight: 1.6, mb: 2 }}>
              {current.question}
            </Typography>

            {showHint && current.hint && (
              <Alert severity="info" sx={{ mb: 2 }}>
                <strong>Hint.</strong> {current.hint}
              </Alert>
            )}

            {showAnswer && current.answer && (
              <Alert severity="success" sx={{ mb: 2 }}>
                <strong>Answer.</strong> {current.answer}
              </Alert>
            )}

            <Stack direction="row" spacing={1} flexWrap="wrap">
              {!showHint && (
                <Button size="small" onClick={revealHint}
                  disabled={!list.find(t => t.id === current.id)?.hasHint}>
                  Show hint
                </Button>
              )}
              {!showAnswer && (
                <Button size="small" onClick={revealAnswer}>Reveal answer</Button>
              )}
              {showAnswer && !logged && (
                <>
                  <Button size="small" startIcon={<SentimentSatisfiedAlt />}
                    color="success"
                    onClick={() => log(true)}>
                    Got it
                  </Button>
                  <Button size="small" startIcon={<SentimentDissatisfied />}
                    onClick={() => log(false)}>
                    Stumped me
                  </Button>
                </>
              )}
              {logged && <Chip size="small" label="Logged" color="success" />}
            </Stack>
          </CardContent>
        </Card>
      )}

      <Stack direction="row" justifyContent="space-between">
        <Button startIcon={<NavigateBefore />} onClick={() => go(-1)} disabled={list.length === 0}>
          Previous
        </Button>
        <Button endIcon={<NavigateNext />} onClick={() => go(1)} disabled={list.length === 0}>
          Next
        </Button>
      </Stack>
    </Stack>
  );
}
