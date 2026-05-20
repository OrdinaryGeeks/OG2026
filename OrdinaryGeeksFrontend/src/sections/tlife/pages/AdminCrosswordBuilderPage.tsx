import {
  Alert, Box, Button, Card, CardContent, Checkbox, Chip,
  CircularProgress, Divider, FormControlLabel, IconButton, MenuItem,
  Stack, TextField, Tooltip, Typography,
} from '@mui/material';
import {
  ArrowBack, AutoAwesome, Save,
} from '@mui/icons-material';
import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { GenerateCrosswordResult } from '../types';

/**
 * Admin-only Crossword Builder. The owner pastes word/clue pairs in a
 * textarea, clicks Generate, and sees the resulting interlocking grid
 * along with which words couldn't be placed. They can iterate (edit
 * the source, regenerate) until happy, then Save publishes it.
 */
export function AdminCrosswordBuilderPage() {
  const nav = useNavigate();

  const [source, setSource] = useState(SAMPLE_SOURCE);
  const [gridSize, setGridSize] = useState(15);
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [category, setCategory] = useState('general');
  const [difficulty, setDifficulty] = useState(2);
  const [isPublished, setIsPublished] = useState(true);

  const [generating, setGenerating] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [result, setResult] = useState<GenerateCrosswordResult | null>(null);

  async function generate() {
    setGenerating(true);
    setError(null);
    setSuccess(null);
    try {
      const r = await api.generateCrossword(source, gridSize);
      setResult(r);
    } catch (e) { setError(errorMessage(e)); }
    finally { setGenerating(false); }
  }

  async function save() {
    if (!result) return;
    if (!name.trim()) { setError('Name is required.'); return; }
    if (result.placed.length === 0) { setError('Nothing to save — no words were placed.'); return; }
    setSaving(true); setError(null);
    try {
      const saved = await api.saveCrossword({
        name: name.trim(),
        description: description.trim(),
        category: category.trim() || 'general',
        difficulty,
        gridSize: result.gridSize,
        isPublished,
        entries: result.placed,
      });
      setSuccess(`Saved "${saved.name}" with ${result.placed.length} entries.`);
    } catch (e) { setError(errorMessage(e)); }
    finally { setSaving(false); }
  }

  return (
    <Stack spacing={3}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav('/tlife/admin/crosswords')}><ArrowBack /></IconButton>
        <Box flexGrow={1}>
          <Typography variant="caption" color="text.secondary">Admin</Typography>
          <Typography variant="h4" fontWeight={700}>Crossword Builder</Typography>
        </Box>
      </Stack>

      <Typography color="text.secondary" sx={{ maxWidth: 760 }}>
        Paste word/clue pairs below — one per line, format <code>WORD: clue</code>. Click Generate to lay
        them out on the grid. Edit and regenerate as many times as you like; Save when the layout looks
        good. Words that couldn't be placed are listed so you can rework them or drop them.
      </Typography>

      {error && <Alert severity="error" onClose={() => setError(null)}>{error}</Alert>}
      {success && <Alert severity="success" onClose={() => setSuccess(null)}>{success}</Alert>}

      <Stack direction={{ xs: 'column', lg: 'row' }} spacing={3}>
        <Stack spacing={2} sx={{ flex: 1, minWidth: 0 }}>
          <Typography variant="h6">1. Words &amp; clues</Typography>
          <TextField
            value={source}
            onChange={e => setSource(e.target.value)}
            multiline
            minRows={14}
            placeholder={'STRENGTH: What weightlifters build over months and years\nPROTEIN: Macronutrient found in chicken, fish, and beans\n…'}
            inputProps={{ style: { fontFamily: 'monospace', fontSize: 13 } }}
          />
          <Stack direction="row" spacing={2} alignItems="center">
            <TextField
              label="Grid size"
              size="small" type="number"
              value={gridSize}
              onChange={e => setGridSize(Math.max(8, Math.min(25, Number(e.target.value) || 15)))}
              sx={{ width: 110 }}
              inputProps={{ min: 8, max: 25 }}
            />
            <Button variant="contained" startIcon={<AutoAwesome />}
              onClick={generate} disabled={generating || !source.trim()}>
              {generating ? 'Generating…' : 'Generate'}
            </Button>
          </Stack>
        </Stack>

        <Box sx={{ flex: 1, minWidth: 0 }}>
          <Typography variant="h6" gutterBottom>2. Preview</Typography>
          {generating ? (
            <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>
          ) : result ? (
            <PreviewBlock result={result} />
          ) : (
            <Card variant="outlined">
              <CardContent>
                <Typography color="text.secondary">
                  Run Generate to see the layout. The grid will look like a real crossword with cells
                  populated by your words.
                </Typography>
              </CardContent>
            </Card>
          )}
        </Box>
      </Stack>

      <Divider />

      <Typography variant="h6">3. Save</Typography>
      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
        <TextField label="Puzzle name" value={name}
          onChange={e => setName(e.target.value)}
          sx={{ flex: 2 }} required />
        <TextField label="Category" select value={category}
          onChange={e => setCategory(e.target.value)}
          sx={{ flex: 1 }}>
          {['general', 'fitness', 'nutrition', 'mindfulness', 'community'].map(c =>
            <MenuItem key={c} value={c}>{c}</MenuItem>)}
        </TextField>
        <TextField label="Difficulty" select value={difficulty}
          onChange={e => setDifficulty(Number(e.target.value))}
          sx={{ flex: 1 }}>
          {[1, 2, 3, 4, 5].map(d =>
            <MenuItem key={d} value={d}>{'★'.repeat(d)}{'☆'.repeat(5 - d)}</MenuItem>)}
        </TextField>
      </Stack>
      <TextField label="Description (optional)" value={description}
        onChange={e => setDescription(e.target.value)}
        multiline minRows={2} />
      <Stack direction="row" alignItems="center" spacing={2}>
        <FormControlLabel
          control={<Checkbox checked={isPublished} onChange={e => setIsPublished(e.target.checked)} />}
          label="Publish immediately (visible to players)"
        />
        <Box flexGrow={1} />
        <Button variant="contained" size="large" startIcon={<Save />}
          onClick={save} disabled={saving || !result || result.placed.length === 0}>
          {saving ? 'Saving…' : 'Save puzzle'}
        </Button>
      </Stack>
    </Stack>
  );
}

const SAMPLE_SOURCE =
  `STRENGTH: What weightlifters build over months and years
PROTEIN: Macronutrient found in chicken, fish, and beans
CARDIO: Heart-rate training, often involving running or cycling
REST: What happens between sets — and at night
FORM: Proper technique on a lift
STEADY: How a calm breath should be
GENTLE: Kind to yourself, especially on hard days
BREATH: The first thing meditation teachers point you toward
HOPE: A four-letter virtue Saint Paul put alongside faith and love
PATIENT: Quality you need to see real change in your body
WATER: Drink eight glasses, give or take
OATS: Slow-burning breakfast grain`;

// ── Preview ────────────────────────────────────────────────────────────────

function PreviewBlock({ result }: { result: GenerateCrosswordResult }) {
  const grid = useMemo(() => buildPreviewGrid(result), [result]);
  const across = result.placed.filter(p => p.direction === 'across');
  const down = result.placed.filter(p => p.direction === 'down');

  return (
    <Stack spacing={2}>
      <Card variant="outlined">
        <CardContent>
          <Box sx={{ overflowX: 'auto' }}>
            <Box sx={{
              display: 'inline-grid',
              gridTemplateColumns: `repeat(${result.gridSize}, 24px)`,
              gap: 0.25,
            }}>
              {grid.flatMap((row, r) =>
                row.map((cell, c) => (
                  <Box
                    key={`${r},${c}`}
                    sx={{
                      width: 24, height: 24,
                      bgcolor: cell.letter ? 'background.paper' : 'action.disabledBackground',
                      border: cell.letter ? '1px solid' : 'none',
                      borderColor: 'divider',
                      position: 'relative',
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'center',
                      fontFamily: 'monospace',
                      fontWeight: 600,
                      fontSize: 13,
                    }}
                  >
                    {cell.number != null && (
                      <Box sx={{
                        position: 'absolute', top: 0, left: 1,
                        fontSize: 8, fontWeight: 700, lineHeight: 1,
                      }}>{cell.number}</Box>
                    )}
                    {cell.letter}
                  </Box>
                ))
              )}
            </Box>
          </Box>
          <Stack direction="row" spacing={1} mt={2}>
            <Chip size="small" color="success" label={`${result.placed.length} placed`} />
            {result.dropped.length > 0 && (
              <Chip size="small" color="warning" label={`${result.dropped.length} dropped`} />
            )}
          </Stack>
        </CardContent>
      </Card>

      {result.dropped.length > 0 && (
        <Alert severity="warning">
          <strong>Couldn't place:</strong> {result.dropped.join(', ')}.
          Try shortening these, or removing similar-length words to let the layout breathe.
        </Alert>
      )}

      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
        <Card variant="outlined" sx={{ flex: 1 }}>
          <CardContent>
            <Typography variant="subtitle2" gutterBottom>Across</Typography>
            {across.map(p => (
              <Box key={`a${p.number}`} mb={0.5}>
                <Typography variant="body2">
                  <strong>{p.number}.</strong> {p.clue}{' '}
                  <Tooltip title={p.answer}><span style={{ color: '#999' }}>({p.answer.length})</span></Tooltip>
                </Typography>
              </Box>
            ))}
          </CardContent>
        </Card>
        <Card variant="outlined" sx={{ flex: 1 }}>
          <CardContent>
            <Typography variant="subtitle2" gutterBottom>Down</Typography>
            {down.map(p => (
              <Box key={`d${p.number}`} mb={0.5}>
                <Typography variant="body2">
                  <strong>{p.number}.</strong> {p.clue}{' '}
                  <Tooltip title={p.answer}><span style={{ color: '#999' }}>({p.answer.length})</span></Tooltip>
                </Typography>
              </Box>
            ))}
          </CardContent>
        </Card>
      </Stack>
    </Stack>
  );
}

function buildPreviewGrid(result: GenerateCrosswordResult)
  : { letter: string; number: number | null }[][] {
  const n = result.gridSize;
  const grid: { letter: string; number: number | null }[][] = Array.from(
    { length: n }, () => Array.from({ length: n }, () => ({ letter: '', number: null })));
  for (const p of result.placed) {
    const dr = p.direction === 'across' ? 0 : 1;
    const dc = p.direction === 'across' ? 1 : 0;
    for (let i = 0; i < p.answer.length; i++) {
      const r = p.startRow + i * dr;
      const c = p.startCol + i * dc;
      if (r >= 0 && r < n && c >= 0 && c < n) {
        grid[r][c].letter = p.answer[i];
      }
    }
    if (p.startRow >= 0 && p.startRow < n && p.startCol >= 0 && p.startCol < n) {
      grid[p.startRow][p.startCol].number = p.number;
    }
  }
  return grid;
}
