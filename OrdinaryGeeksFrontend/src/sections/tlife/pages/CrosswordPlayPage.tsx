import {
  Alert, Box, Button, Card, CardContent, CircularProgress, IconButton,
  Stack, Typography,
} from '@mui/material';
import {
  ArrowBack, CheckCircle, Lightbulb, AutoFixHigh, RestartAlt,
} from '@mui/icons-material';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { CrosswordPlay, CrosswordClue } from '../types';

const AUTOSAVE_DEBOUNCE_MS = 1500;

/**
 * Crossword gameplay. The grid is a sparse set of letter-cells coming
 * from the server. The player types into the active cell; typing
 * auto-advances along the current word, and the active word is the
 * first match for the selected cell's (row,col) in the current
 * direction (across by default, toggled by clicking the same cell
 * again or pressing Tab).
 */
export function CrosswordPlayPage() {
  const { id = '' } = useParams<{ id: string }>();
  const nav = useNavigate();
  const [puzzle, setPuzzle] = useState<CrosswordPlay | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [cells, setCells] = useState<string[][]>([]); // [row][col]
  const [active, setActive] = useState<{ row: number; col: number; direction: 'across' | 'down' } | null>(null);
  const [solved, setSolved] = useState(false);
  const [correctness, setCorrectness] = useState<{
    correct: number; total: number; hintsUsed: number; penaltyMs: number;
  } | null>(null);
  const [resumedAt, setResumedAt] = useState<string | null>(null);
  const [savingDraft, setSavingDraft] = useState(false);
  const [hintsUsed, setHintsUsed] = useState(0);
  const [hinting, setHinting] = useState(false);
  /** Cells the server has revealed for this puzzle — keys are "row,col". */
  const [revealedCells, setRevealedCells] = useState<Set<string>>(new Set());
  const startedAtRef = useRef<number>(Date.now());
  const saveTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const dirtyRef = useRef(false);
  const cellsRef = useRef<string[][]>([]);
  // Skip the autosave that the very first setCells (after load) would otherwise trigger.
  const hydratingRef = useRef(true);

  // Keep a ref alongside the React state so the unmount cleanup can
  // read the latest cells without relying on closure.
  useEffect(() => { cellsRef.current = cells; }, [cells]);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    hydratingRef.current = true;
    Promise.all([api.playCrossword(id), api.getCrosswordDraft(id)])
      .then(([p, draft]) => {
        if (!alive) return;
        setPuzzle(p);
        const empty: string[][] = Array.from({ length: p.gridSize },
          () => Array.from({ length: p.gridSize }, () => ''));
        // Overlay any saved draft cells onto the empty grid (defensive in case
        // the grid size changed since the draft was saved).
        if (draft && Array.isArray(draft.cells)) {
          for (let r = 0; r < Math.min(p.gridSize, draft.cells.length); r++) {
            const row = draft.cells[r] ?? [];
            for (let c = 0; c < Math.min(p.gridSize, row.length); c++) {
              if (typeof row[c] === 'string') empty[r][c] = row[c];
            }
          }
          setResumedAt(draft.updatedAt);
          setHintsUsed(draft.hintsUsed ?? 0);
          setRevealedCells(new Set(draft.revealedCells ?? []));
        } else {
          setResumedAt(null);
          setHintsUsed(0);
          setRevealedCells(new Set());
        }
        setCells(empty);
        startedAtRef.current = Date.now();
        // Allow autosave to fire on subsequent edits but not on this hydration.
        setTimeout(() => { hydratingRef.current = false; }, 0);
      })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [id]);

  const scheduleAutosave = useCallback(() => {
    if (hydratingRef.current) return;
    dirtyRef.current = true;
    if (saveTimerRef.current) clearTimeout(saveTimerRef.current);
    saveTimerRef.current = setTimeout(async () => {
      const snapshot = cellsRef.current;
      setSavingDraft(true);
      try {
        await api.saveCrosswordDraft(id, snapshot);
        dirtyRef.current = false;
      } catch {
        // Autosave failures aren't user-facing — the next keystroke
        // re-arms the timer.
      } finally {
        setSavingDraft(false);
      }
    }, AUTOSAVE_DEBOUNCE_MS);
  }, [id]);

  // Fire autosave whenever cells change, except during initial hydration.
  useEffect(() => {
    if (!puzzle) return;
    if (hydratingRef.current) return;
    scheduleAutosave();
  }, [cells, puzzle, scheduleAutosave]);

  // On unmount: flush any pending draft synchronously via sendBeacon so a
  // page navigation doesn't lose the most recent keystrokes.
  useEffect(() => {
    return () => {
      if (saveTimerRef.current) clearTimeout(saveTimerRef.current);
      if (dirtyRef.current) {
        // Best-effort fire-and-forget save. Not awaited because unmount is sync.
        api.saveCrosswordDraft(id, cellsRef.current).catch(() => {});
      }
    };
  }, [id]);

  const lookup = useMemo(() => {
    if (!puzzle) return null;
    const cellSet = new Set(puzzle.cells.map(c => `${c.row},${c.col}`));
    const numberByCell = new Map<string, number>();
    for (const c of puzzle.cells) {
      if (c.number != null) numberByCell.set(`${c.row},${c.col}`, c.number);
    }
    // For each cell, find the across and down clue numbers it belongs to.
    const acrossByCell = new Map<string, number>();
    const downByCell = new Map<string, number>();
    for (const clue of puzzle.clues) {
      const dr = clue.direction === 'across' ? 0 : 1;
      const dc = clue.direction === 'across' ? 1 : 0;
      for (let i = 0; i < clue.length; i++) {
        const key = `${clue.startRow + i * dr},${clue.startCol + i * dc}`;
        if (clue.direction === 'across') acrossByCell.set(key, clue.number);
        else downByCell.set(key, clue.number);
      }
    }
    return { cellSet, numberByCell, acrossByCell, downByCell };
  }, [puzzle]);

  function isLetterCell(r: number, c: number): boolean {
    return lookup?.cellSet.has(`${r},${c}`) ?? false;
  }

  function activeClueNumber(): number | null {
    if (!active || !lookup) return null;
    const key = `${active.row},${active.col}`;
    return (active.direction === 'across' ? lookup.acrossByCell : lookup.downByCell).get(key) ?? null;
  }

  function selectCell(row: number, col: number) {
    if (!isLetterCell(row, col)) return;
    if (active && active.row === row && active.col === col) {
      // Toggle direction.
      const otherDir = active.direction === 'across' ? 'down' : 'across';
      const otherClue = lookup?.[otherDir === 'across' ? 'acrossByCell' : 'downByCell'].get(`${row},${col}`);
      if (otherClue != null) setActive({ row, col, direction: otherDir });
    } else {
      // Prefer the direction the cell is part of (across first if both).
      const dir = lookup?.acrossByCell.has(`${row},${col}`) ? 'across' : 'down';
      setActive({ row, col, direction: dir });
    }
  }

  function setLetterAt(row: number, col: number, letter: string) {
    setCells(prev => {
      const next = prev.map(r => [...r]);
      next[row][col] = letter.toUpperCase().slice(0, 1);
      return next;
    });
  }

  function advance() {
    if (!active || !puzzle) return;
    const dr = active.direction === 'across' ? 0 : 1;
    const dc = active.direction === 'across' ? 1 : 0;
    let r = active.row + dr;
    let c = active.col + dc;
    while (r < puzzle.gridSize && c < puzzle.gridSize && isLetterCell(r, c)) {
      // Skip cells the user already filled — go to the next empty one.
      if (!cells[r][c]) { setActive({ ...active, row: r, col: c }); return; }
      r += dr; c += dc;
    }
    // If the row ran out, leave the active cell where it was.
  }

  function backspaceFrom() {
    if (!active) return;
    const dr = active.direction === 'across' ? 0 : -1;
    const dc = active.direction === 'across' ? -1 : 0;
    const r = active.row + dr;
    const c = active.col + dc;
    if (r >= 0 && c >= 0 && isLetterCell(r, c)) {
      setLetterAt(r, c, '');
      setActive({ ...active, row: r, col: c });
    }
  }

  function onKey(e: React.KeyboardEvent) {
    if (!active) return;
    const key = e.key;
    if (key.length === 1 && /[a-zA-Z]/.test(key)) {
      e.preventDefault();
      setLetterAt(active.row, active.col, key);
      advance();
    } else if (key === 'Backspace') {
      e.preventDefault();
      if (cells[active.row][active.col]) {
        setLetterAt(active.row, active.col, '');
      } else {
        backspaceFrom();
      }
    } else if (key === 'ArrowRight') { move(0, 1); e.preventDefault(); }
      else if (key === 'ArrowLeft') { move(0, -1); e.preventDefault(); }
      else if (key === 'ArrowDown') { move(1, 0); e.preventDefault(); }
      else if (key === 'ArrowUp') { move(-1, 0); e.preventDefault(); }
      else if (key === 'Tab' || key === ' ') {
        e.preventDefault();
        if (active) {
          const otherDir = active.direction === 'across' ? 'down' : 'across';
          const has = lookup?.[otherDir === 'across' ? 'acrossByCell' : 'downByCell'].get(`${active.row},${active.col}`);
          if (has != null) setActive({ ...active, direction: otherDir });
        }
      }
  }

  function move(dr: number, dc: number) {
    if (!active || !puzzle) return;
    let r = active.row + dr;
    let c = active.col + dc;
    while (r >= 0 && c >= 0 && r < puzzle.gridSize && c < puzzle.gridSize) {
      if (isLetterCell(r, c)) {
        const newDir: 'across' | 'down' =
          dr === 0 ? 'across' : 'down';
        setActive({ row: r, col: c, direction: newDir });
        return;
      }
      r += dr; c += dc;
    }
  }

  async function check() {
    setError(null);
    setSolved(false);
    setCorrectness(null);
    // Cancel any pending autosave; the complete-call below will delete
    // the server-side draft if the puzzle is solved.
    if (saveTimerRef.current) clearTimeout(saveTimerRef.current);
    try {
      const r = await api.completeCrossword(id, cells, Date.now() - startedAtRef.current);
      setSolved(r.solved);
      setCorrectness({
        correct: r.correctCells, total: r.totalCells,
        hintsUsed: r.hintsUsed, penaltyMs: r.penaltyMs,
      });
      if (r.solved) {
        dirtyRef.current = false;
        setResumedAt(null);
      }
    } catch (e) { setError(errorMessage(e)); }
  }

  async function clearAll() {
    if (!puzzle) return;
    if (saveTimerRef.current) clearTimeout(saveTimerRef.current);
    setCells(Array.from({ length: puzzle.gridSize },
      () => Array.from({ length: puzzle.gridSize }, () => '')));
    setSolved(false);
    setCorrectness(null);
    setResumedAt(null);
    setHintsUsed(0);
    setRevealedCells(new Set());
    startedAtRef.current = Date.now();
    dirtyRef.current = false;
    try { await api.clearCrosswordDraft(id); } catch { /* non-fatal */ }
  }

  async function requestHint() {
    if (!puzzle || !active || hinting) return;
    if (!isLetterCell(active.row, active.col)) return;
    setHinting(true);
    setError(null);
    try {
      const r = await api.requestCrosswordHint(id, active.row, active.col);
      // The server-side draft already incremented HintsUsed and persisted
      // the revealed letter; mirror locally and let the existing autosave
      // path (cells only — never the counter) keep things in sync.
      setCells(prev => {
        const next = prev.map(row => [...row]);
        next[r.row][r.col] = r.letter;
        return next;
      });
      setHintsUsed(r.hintsUsed);
      setRevealedCells(prev => {
        const next = new Set(prev);
        next.add(`${r.row},${r.col}`);
        return next;
      });
      // Advance to the next empty cell along the current word.
      const dr = active.direction === 'across' ? 0 : 1;
      const dc = active.direction === 'across' ? 1 : 0;
      let nr = active.row + dr;
      let nc = active.col + dc;
      while (nr < puzzle.gridSize && nc < puzzle.gridSize && isLetterCell(nr, nc)) {
        if (!cells[nr][nc]) { setActive({ ...active, row: nr, col: nc }); break; }
        nr += dr; nc += dc;
      }
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setHinting(false);
    }
  }

  async function requestHintWord() {
    if (!puzzle || !active || hinting) return;
    const number = activeClueNumber();
    if (number == null) return;
    setHinting(true);
    setError(null);
    try {
      const r = await api.requestCrosswordHintWord(id, number, active.direction);
      setCells(prev => {
        const next = prev.map(row => [...row]);
        for (const cell of r.cells) next[cell.row][cell.col] = cell.letter;
        return next;
      });
      setHintsUsed(r.hintsUsed);
      setRevealedCells(prev => {
        const next = new Set(prev);
        for (const cell of r.cells) next.add(`${cell.row},${cell.col}`);
        return next;
      });
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setHinting(false);
    }
  }

  if (loading) {
    return <Box display="flex" justifyContent="center" py={6}><CircularProgress /></Box>;
  }
  if (error || !puzzle) {
    return <Alert severity="error">{error ?? 'Puzzle not found.'}</Alert>;
  }

  const activeNumber = activeClueNumber();
  const activeClue = activeNumber != null && active
    ? puzzle.clues.find(c => c.number === activeNumber && c.direction === active.direction)
    : null;

  return (
    <Stack spacing={2}
      onKeyDown={onKey}
      tabIndex={0}
      sx={{ outline: 'none' }}>
      <Stack direction="row" alignItems="center" spacing={1}>
        <IconButton onClick={() => nav('/tlife/mind/crosswords')}><ArrowBack /></IconButton>
        <Box flexGrow={1}>
          <Typography variant="caption" color="text.secondary">Crossword</Typography>
          <Typography variant="h5" fontWeight={700}>{puzzle.name}</Typography>
        </Box>
        <Button
          startIcon={<Lightbulb />}
          onClick={requestHint}
          disabled={!active || hinting || solved}
          title={active ? 'Reveal the selected letter (+30s)' : 'Select a cell first'}
        >
          Hint (+30s)
        </Button>
        <Button
          startIcon={<AutoFixHigh />}
          onClick={requestHintWord}
          disabled={!active || hinting || solved}
          title="Reveal the whole active word — costs 30s per empty letter"
        >
          Reveal word
        </Button>
        <Button startIcon={<RestartAlt />} onClick={clearAll}>Clear</Button>
        <Button variant="contained" onClick={check}>Check</Button>
      </Stack>

      <Stack direction="row" spacing={1.5} alignItems="center" sx={{ minHeight: 18 }}>
        {resumedAt && !solved && (
          <Typography variant="caption" color="text.secondary">
            Resumed from {new Date(resumedAt).toLocaleString()}.
          </Typography>
        )}
        {hintsUsed > 0 && !solved && (
          <Typography variant="caption" color="warning.main">
            {hintsUsed} hint{hintsUsed === 1 ? '' : 's'} used (+{hintsUsed * 30}s)
          </Typography>
        )}
        {savingDraft && (
          <Typography variant="caption" color="text.secondary">Saving…</Typography>
        )}
      </Stack>

      {solved && (
        <Alert severity="success" icon={<CheckCircle />}>
          You solved it. Nice work.
          {correctness && correctness.hintsUsed > 0 && (
            <> Final time includes a {Math.round(correctness.penaltyMs / 1000)}s hint penalty
              ({correctness.hintsUsed} hint{correctness.hintsUsed === 1 ? '' : 's'}).</>
          )}
        </Alert>
      )}
      {correctness && !solved && (
        <Alert severity="info">
          {correctness.correct} of {correctness.total} cells correct.
        </Alert>
      )}

      {activeClue && (
        <Card variant="outlined">
          <CardContent sx={{ py: 1.5 }}>
            <Typography variant="body2">
              <strong>{activeClue.number} {activeClue.direction.toUpperCase()}.</strong> {activeClue.clue}{' '}
              <span style={{ color: '#888' }}>({activeClue.length})</span>
            </Typography>
          </CardContent>
        </Card>
      )}

      <Stack direction={{ xs: 'column', md: 'row' }} spacing={3}>
        <GridView puzzle={puzzle} cells={cells}
          active={active}
          isLetterCell={isLetterCell}
          numberAt={(r, c) => lookup?.numberByCell.get(`${r},${c}`) ?? null}
          revealedCells={revealedCells}
          onCellClick={selectCell} />

        <Stack spacing={2} sx={{ minWidth: 260 }}>
          <ClueList title="Across" clues={puzzle.clues.filter(c => c.direction === 'across')}
            active={active}
            onPick={c => setActive({ row: c.startRow, col: c.startCol, direction: 'across' })} />
          <ClueList title="Down" clues={puzzle.clues.filter(c => c.direction === 'down')}
            active={active}
            onPick={c => setActive({ row: c.startRow, col: c.startCol, direction: 'down' })} />
        </Stack>
      </Stack>
    </Stack>
  );
}

// ── Grid ────────────────────────────────────────────────────────────────────

function GridView(props: {
  puzzle: CrosswordPlay;
  cells: string[][];
  active: { row: number; col: number; direction: 'across' | 'down' } | null;
  isLetterCell: (r: number, c: number) => boolean;
  numberAt: (r: number, c: number) => number | null;
  revealedCells: Set<string>;
  onCellClick: (r: number, c: number) => void;
}) {
  const { puzzle, cells, active, isLetterCell, numberAt, revealedCells, onCellClick } = props;
  const cellSize = puzzle.gridSize > 16 ? 28 : 36;

  // Highlight cells in the active word.
  const activeCells = new Set<string>();
  if (active) {
    const dr = active.direction === 'across' ? 0 : 1;
    const dc = active.direction === 'across' ? 1 : 0;
    // Walk backward to start.
    let r = active.row, c = active.col;
    while (r - dr >= 0 && c - dc >= 0 && isLetterCell(r - dr, c - dc)) { r -= dr; c -= dc; }
    while (r < puzzle.gridSize && c < puzzle.gridSize && isLetterCell(r, c)) {
      activeCells.add(`${r},${c}`);
      r += dr; c += dc;
    }
  }

  return (
    <Box sx={{
      display: 'inline-grid',
      gridTemplateColumns: `repeat(${puzzle.gridSize}, ${cellSize}px)`,
      gap: 0,
      bgcolor: 'background.default',
      padding: 0,
      border: '2px solid',
      borderColor: 'text.primary',
    }}>
      {Array.from({ length: puzzle.gridSize }).flatMap((_, r) =>
        Array.from({ length: puzzle.gridSize }).map((_, c) => {
          const isLetter = isLetterCell(r, c);
          const isActiveCell = active && active.row === r && active.col === c;
          const isActiveWord = activeCells.has(`${r},${c}`);
          const num = numberAt(r, c);
          return (
            <Box
              key={`${r},${c}`}
              onClick={() => onCellClick(r, c)}
              sx={{
                width: cellSize,
                height: cellSize,
                bgcolor: !isLetter
                  ? 'text.primary'
                  : isActiveCell
                    ? 'warning.light'
                    : isActiveWord
                      ? 'primary.light'
                      : 'background.paper',
                color: 'text.primary',
                borderRight: c < puzzle.gridSize - 1 ? '1px solid' : 'none',
                borderBottom: r < puzzle.gridSize - 1 ? '1px solid' : 'none',
                borderColor: 'text.disabled',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                position: 'relative',
                cursor: isLetter ? 'pointer' : 'default',
                fontFamily: 'monospace',
                fontWeight: 700,
                fontSize: cellSize > 30 ? 18 : 15,
                userSelect: 'none',
              }}
            >
              {num != null && isLetter && (
                <Box sx={{
                  position: 'absolute', top: 1, left: 2,
                  fontSize: 9, fontWeight: 700, lineHeight: 1,
                }}>{num}</Box>
              )}
              {isLetter && (
                (() => {
                  const wasRevealed = revealedCells.has(`${r},${c}`);
                  return (
                    <Box component="span" sx={{
                      color: wasRevealed ? 'info.dark' : 'inherit',
                      fontStyle: wasRevealed ? 'italic' : 'normal',
                    }}>
                      {cells[r]?.[c] ?? ''}
                    </Box>
                  );
                })()
              )}
            </Box>
          );
        })
      )}
    </Box>
  );
}

function ClueList(props: {
  title: string;
  clues: CrosswordClue[];
  active: { row: number; col: number; direction: 'across' | 'down' } | null;
  onPick: (c: CrosswordClue) => void;
}) {
  const { title, clues, active, onPick } = props;
  return (
    <Card variant="outlined">
      <CardContent>
        <Typography variant="subtitle2" gutterBottom>{title}</Typography>
        <Stack spacing={0.5}>
          {clues.map(c => {
            const isActive = active != null
              && active.direction === c.direction
              && active.row >= c.startRow
              && active.col >= c.startCol
              && (c.direction === 'across'
                ? active.row === c.startRow && active.col < c.startCol + c.length
                : active.col === c.startCol && active.row < c.startRow + c.length);
            return (
              <Box
                key={`${c.direction}-${c.number}`}
                onClick={() => onPick(c)}
                sx={{
                  cursor: 'pointer',
                  p: 0.5,
                  borderRadius: 0.5,
                  bgcolor: isActive ? 'action.selected' : 'transparent',
                  '&:hover': { bgcolor: 'action.hover' },
                }}
              >
                <Typography variant="body2">
                  <strong>{c.number}.</strong> {c.clue} <span style={{ color: '#888' }}>({c.length})</span>
                </Typography>
              </Box>
            );
          })}
        </Stack>
      </CardContent>
    </Card>
  );
}
