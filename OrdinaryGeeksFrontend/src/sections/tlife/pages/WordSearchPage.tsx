import {
  Alert, Box, Button, Card, CardContent, Chip, CircularProgress,
  IconButton, Stack, Typography,
} from '@mui/material';
import { ArrowBack, Refresh } from '@mui/icons-material';
import { useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { WordSearchPuzzle } from '../types';

interface Cell { row: number; col: number; }

/**
 * Word-search gameplay. The player selects a starting cell and an
 * ending cell (drag, or tap-start then tap-end). If the cells form a
 * straight line (horizontal, vertical, or 45-degree diagonal) and the
 * letters along that line spell one of the target words in either
 * direction, the word is marked found. There's no server verification
 * — completion is a client-side observation; the server just records
 * the completion timestamp.
 */
export function WordSearchPage() {
  const { wordListId = '' } = useParams<{ wordListId: string }>();
  const nav = useNavigate();
  const [puzzle, setPuzzle] = useState<WordSearchPuzzle | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [found, setFound] = useState<Set<string>>(new Set());
  const [foundCells, setFoundCells] = useState<Set<string>>(new Set());
  const [start, setStart] = useState<Cell | null>(null);
  const [hover, setHover] = useState<Cell | null>(null);
  const startedAtRef = useRef<number>(Date.now());

  async function newPuzzle() {
    setLoading(true);
    setError(null);
    setFound(new Set());
    setFoundCells(new Set());
    setStart(null);
    setHover(null);
    try {
      const p = await api.newWordSearch(wordListId);
      setPuzzle(p);
      startedAtRef.current = Date.now();
    } catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); }
  }

  useEffect(() => { newPuzzle(); }, [wordListId]);

  // ── Selection logic ──

  const selectedCells: Cell[] = useMemo(() => {
    if (!start || !hover) return [];
    return lineBetween(start, hover);
  }, [start, hover]);

  function onCellClick(c: Cell) {
    if (!puzzle) return;
    if (!start) {
      setStart(c);
      setHover(c);
      return;
    }
    // Confirm selection.
    const cells = lineBetween(start, c);
    if (cells.length > 1) {
      const letters = cells.map(p => puzzle.grid[p.row][p.col]).join('');
      const reversed = [...letters].reverse().join('');
      const match = puzzle.words.find(w => w === letters || w === reversed);
      if (match && !found.has(match)) {
        const nf = new Set(found); nf.add(match); setFound(nf);
        const nc = new Set(foundCells);
        cells.forEach(p => nc.add(`${p.row},${p.col}`));
        setFoundCells(nc);
        if (nf.size === puzzle.words.length) {
          // All words found — log completion.
          const elapsedMs = Date.now() - startedAtRef.current;
          api.completeWordSearch(wordListId, elapsedMs).catch(() => {});
        }
      }
    }
    setStart(null);
    setHover(null);
  }

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }
  if (error || !puzzle) {
    return <Alert severity="error">{error ?? 'Puzzle not available.'}</Alert>;
  }

  const totalFound = found.size;
  const totalWords = puzzle.words.length;
  const done = totalFound === totalWords;

  return (
    <Stack spacing={2}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav('/tlife/mind')}><ArrowBack /></IconButton>
        <Box flexGrow={1}>
          <Typography variant="caption" color="text.secondary">Word Search</Typography>
          <Typography variant="h5" fontWeight={700}>{puzzle.listName}</Typography>
        </Box>
        <Button startIcon={<Refresh />} onClick={newPuzzle}>New puzzle</Button>
      </Stack>

      {done && (
        <Alert severity="success">
          You found all {totalWords} words. Nice. <Button size="small" onClick={newPuzzle}>Another?</Button>
        </Alert>
      )}

      <Stack direction={{ xs: 'column', md: 'row' }} spacing={3}>
        <Box>
          <GridView
            puzzle={puzzle}
            selectedCells={selectedCells}
            foundCells={foundCells}
            onCellClick={onCellClick}
            onCellHover={(c) => { if (start) setHover(c); }}
          />
          <Typography variant="caption" color="text.secondary" mt={1} display="block">
            Tap a starting letter, then tap the ending letter. Words run in 8 directions.
          </Typography>
        </Box>

        <Card variant="outlined" sx={{ minWidth: 220 }}>
          <CardContent>
            <Typography variant="subtitle2" gutterBottom>
              Words ({totalFound}/{totalWords})
            </Typography>
            <Stack spacing={0.5}>
              {puzzle.words.map(w => (
                <Chip
                  key={w}
                  size="small"
                  label={w}
                  variant={found.has(w) ? 'filled' : 'outlined'}
                  color={found.has(w) ? 'success' : 'default'}
                  sx={{ textDecoration: found.has(w) ? 'line-through' : 'none' }}
                />
              ))}
            </Stack>
          </CardContent>
        </Card>
      </Stack>
    </Stack>
  );
}

// ── Grid display ──────────────────────────────────────────────────────────

function GridView(props: {
  puzzle: WordSearchPuzzle;
  selectedCells: Cell[];
  foundCells: Set<string>;
  onCellClick: (c: Cell) => void;
  onCellHover: (c: Cell) => void;
}) {
  const { puzzle, selectedCells, foundCells, onCellClick, onCellHover } = props;
  const selSet = new Set(selectedCells.map(p => `${p.row},${p.col}`));
  const cellSize = puzzle.size > 14 ? 26 : 32;

  return (
    <Box sx={{
      display: 'inline-grid',
      gridTemplateColumns: `repeat(${puzzle.size}, ${cellSize}px)`,
      gap: 0.25,
      userSelect: 'none',
      bgcolor: 'background.paper',
      p: 1,
      borderRadius: 1,
      border: '1px solid',
      borderColor: 'divider',
    }}>
      {puzzle.grid.flatMap((row, r) =>
        row.map((ch, c) => {
          const key = `${r},${c}`;
          const isFound = foundCells.has(key);
          const isSelected = selSet.has(key);
          return (
            <Box
              key={key}
              onMouseDown={() => onCellClick({ row: r, col: c })}
              onMouseEnter={() => onCellHover({ row: r, col: c })}
              sx={{
                width: cellSize, height: cellSize,
                display: 'flex', alignItems: 'center', justifyContent: 'center',
                bgcolor: isFound
                  ? 'success.light'
                  : isSelected
                    ? 'primary.light'
                    : 'action.hover',
                color: isFound || isSelected ? 'primary.contrastText' : 'text.primary',
                fontWeight: 600,
                fontFamily: 'monospace',
                fontSize: cellSize > 28 ? 16 : 14,
                cursor: 'pointer',
                borderRadius: 0.5,
                transition: 'background-color 80ms',
              }}
            >
              {ch}
            </Box>
          );
        })
      )}
    </Box>
  );
}

// ── Geometry helpers ──────────────────────────────────────────────────────

function lineBetween(a: Cell, b: Cell): Cell[] {
  const dr = b.row - a.row;
  const dc = b.col - a.col;
  const adr = Math.abs(dr), adc = Math.abs(dc);
  // Only accept horizontal, vertical, or 45-degree diagonal lines.
  if (!(adr === 0 || adc === 0 || adr === adc)) return [];
  const steps = Math.max(adr, adc);
  if (steps === 0) return [a];
  const stepR = Math.sign(dr), stepC = Math.sign(dc);
  const cells: Cell[] = [];
  for (let i = 0; i <= steps; i++) {
    cells.push({ row: a.row + i * stepR, col: a.col + i * stepC });
  }
  return cells;
}
