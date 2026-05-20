import {
  Alert, Box, Button, Card, CardContent, Chip, CircularProgress,
  IconButton, Stack, TextField, Typography,
} from '@mui/material';
import { ArrowBack, Refresh } from '@mui/icons-material';
import { useEffect, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { ScrambleResult, WordScramblePuzzle } from '../types';

export function WordScramblePage() {
  const { wordListId = '' } = useParams<{ wordListId: string }>();
  const nav = useNavigate();
  const [puzzle, setPuzzle] = useState<WordScramblePuzzle | null>(null);
  const [answers, setAnswers] = useState<string[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<ScrambleResult | null>(null);
  const [checking, setChecking] = useState(false);
  const startedAtRef = useRef<number>(Date.now());

  async function newPuzzle() {
    setLoading(true);
    setError(null);
    setResult(null);
    try {
      const p = await api.newWordScramble(wordListId);
      setPuzzle(p);
      setAnswers(p.words.map(() => ''));
      startedAtRef.current = Date.now();
    } catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); }
  }

  useEffect(() => { newPuzzle(); }, [wordListId]);

  async function check() {
    if (!puzzle) return;
    setChecking(true);
    try {
      const r = await api.checkScramble(
        wordListId, answers, Date.now() - startedAtRef.current);
      setResult(r);
    } catch (e) { setError(errorMessage(e)); }
    finally { setChecking(false); }
  }

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }
  if (error || !puzzle) {
    return <Alert severity="error">{error ?? 'Puzzle not available.'}</Alert>;
  }

  const correctSet = new Set((result?.correctAnswers ?? []).map(s => s.toUpperCase()));

  return (
    <Stack spacing={2} maxWidth={620}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav('/tlife/mind')}><ArrowBack /></IconButton>
        <Box flexGrow={1}>
          <Typography variant="caption" color="text.secondary">Word Scramble</Typography>
          <Typography variant="h5" fontWeight={700}>{puzzle.listName}</Typography>
        </Box>
        <Button startIcon={<Refresh />} onClick={newPuzzle}>New puzzle</Button>
      </Stack>

      {result && (
        <Alert
          severity={result.correct === result.total ? 'success' : 'info'}
        >
          You got {result.correct} of {result.total} right.
          {result.correct === result.total && ' Excellent.'}
        </Alert>
      )}

      <Card variant="outlined">
        <CardContent>
          <Stack spacing={1.5}>
            {puzzle.words.map((w, i) => {
              const guess = (answers[i] ?? '').trim().toUpperCase();
              const isCorrect = correctSet.has(guess) && guess.length === w.length;
              return (
                <Stack key={i} direction="row" alignItems="center" spacing={2}>
                  <Chip
                    label={w.scrambled}
                    sx={{
                      fontFamily: 'monospace',
                      fontWeight: 700,
                      fontSize: 18,
                      letterSpacing: 2,
                      minWidth: 140,
                    }}
                  />
                  <TextField
                    size="small"
                    placeholder={`${w.length} letters`}
                    value={answers[i] ?? ''}
                    onChange={e => {
                      const next = [...answers];
                      next[i] = e.target.value;
                      setAnswers(next);
                    }}
                    inputProps={{ maxLength: w.length + 2, style: { textTransform: 'uppercase' } }}
                    error={result != null && !isCorrect}
                    color={result != null && isCorrect ? 'success' : undefined}
                    sx={{ flexGrow: 1 }}
                  />
                </Stack>
              );
            })}
          </Stack>
        </CardContent>
      </Card>

      <Stack direction="row" spacing={1}>
        <Button
          variant="contained"
          onClick={check}
          disabled={checking || answers.every(a => !a.trim())}
        >
          {checking ? 'Checking…' : 'Check answers'}
        </Button>
      </Stack>
    </Stack>
  );
}
