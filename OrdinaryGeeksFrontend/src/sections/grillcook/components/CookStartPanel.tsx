import { useEffect, useMemo, useState } from 'react';
import {
  Alert, Autocomplete, Box, Button, Card, CardActionArea, CardContent,
  Chip, Grid2 as Grid, MenuItem, Paper, Stack, TextField, ToggleButton,
  ToggleButtonGroup, Typography, Divider,
} from '@mui/material';
import OutdoorGrillIcon from '@mui/icons-material/OutdoorGrill';
import PlayArrowIcon from '@mui/icons-material/PlayArrow';
import { useGrillCookStore } from '../store/grillcookStore';
import {
  COOKING_METHODS, METHOD_LABELS,
  type CookingMethod, type KnowledgeEntry, type StartCookSessionRequest,
} from '../types/models';
import { entrySummary, entryTitle, methodLabel } from '../lib/format';

/**
 * Pre-cook setup. Either:
 *   1. Pick a curated/personal card → its targets pre-fill the start form
 *      (still editable before starting).
 *   2. Start blank — fill in food + method + targets manually.
 *
 * On Start, calls [onStart] which is responsible for the POST and any
 * navigation. We don't navigate from here — keeps this purely presentational.
 */
export interface CookStartPanelProps {
  /** Optional pre-selected card (e.g. user clicked "Cook this" from Knowledge). */
  initialEntryId?: string | null;
  onStart: (req: StartCookSessionRequest) => Promise<void>;
}

export function CookStartPanel({ initialEntryId, onStart }: CookStartPanelProps) {
  const entries        = useGrillCookStore(s => s.entries);
  const entriesStatus  = useGrillCookStore(s => s.entriesStatus);
  const refreshEntries = useGrillCookStore(s => s.refreshEntries);

  useEffect(() => {
    if (entriesStatus === 'idle') refreshEntries();
  }, [entriesStatus, refreshEntries]);

  // ── Card selection ──
  const [picked, setPicked] = useState<KnowledgeEntry | null>(null);
  const [methodFilter, setMethodFilter] = useState<CookingMethod | 'all'>('all');

  // Pre-pick on first mount if the caller passed an id.
  useEffect(() => {
    if (initialEntryId && !picked) {
      const found = entries.find(e => e.id === initialEntryId);
      if (found) {
        setPicked(found);
        seedFormFrom(found);
      }
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [initialEntryId, entries.length]);

  // ── Editable start-form values ──
  const [food, setFood]           = useState('');
  const [cut,  setCut]            = useState('');
  const [method, setMethod]       = useState<CookingMethod>('grill');
  const [targetTime, setTargetTime] = useState('');
  const [targetTemp, setTargetTemp] = useState('');
  const [targetInt,  setTargetInt]  = useState('');
  const [notes, setNotes]         = useState('');
  const [busy, setBusy]           = useState(false);
  const [err,  setErr]            = useState('');

  const seedFormFrom = (e: KnowledgeEntry) => {
    setFood(e.food);
    setCut(e.cut ?? '');
    setMethod(e.method);
    setTargetTime(e.timeMinutes != null ? String(e.timeMinutes) : '');
    setTargetTemp(e.tempF != null ? String(e.tempF) : '');
    setTargetInt(e.internalTargetF != null ? String(e.internalTargetF) : '');
    setNotes('');
    setErr('');
  };

  // ── Quick-suggest grid (top N cards) ──
  const suggestions = useMemo(() => {
    const visible = methodFilter === 'all'
      ? entries
      : entries.filter(e => e.method === methodFilter);
    return visible.slice(0, 12);
  }, [entries, methodFilter]);

  const start = async () => {
    if (!food.trim()) { setErr('Food is required.'); return; }
    setBusy(true); setErr('');
    try {
      const num = (s: string): number | null => {
        const t = s.trim();
        if (t === '') return null;
        const n = Number(t);
        return Number.isFinite(n) ? n : null;
      };
      const req: StartCookSessionRequest = {
        knowledgeEntryId: picked?.id ?? null,
        food: food.trim(),
        cut: cut.trim() === '' ? null : cut.trim(),
        method,
        targetTimeMinutes: num(targetTime),
        targetTempF: num(targetTemp),
        targetInternalF: num(targetInt),
        notes: notes.trim() === '' ? null : notes.trim(),
      };
      await onStart(req);
    } catch (e) {
      setErr((e as Error).message ?? 'Could not start session.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Stack spacing={3}>
      {/* Quick picks */}
      <Paper sx={{ p: 2 }}>
        <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ mb: 1.5, flexWrap: 'wrap', gap: 1 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>Quick picks</Typography>
          <ToggleButtonGroup
            value={methodFilter}
            exclusive size="small"
            onChange={(_, v) => { if (v) setMethodFilter(v); }}
          >
            <ToggleButton value="all">All</ToggleButton>
            <ToggleButton value="grill">Grill</ToggleButton>
            <ToggleButton value="oven">Oven</ToggleButton>
            <ToggleButton value="stove">Stovetop</ToggleButton>
          </ToggleButtonGroup>
        </Stack>

        {suggestions.length === 0
          ? <Typography color="text.secondary" variant="body2">No cards available. Add one from the Knowledge tab.</Typography>
          : (
            <Grid container spacing={1.5}>
              {suggestions.map(e => (
                <Grid key={e.id} size={{ xs: 12, sm: 6, md: 4 }}>
                  <Card variant="outlined" sx={{
                    borderColor: picked?.id === e.id ? 'secondary.main' : 'divider',
                    borderWidth: picked?.id === e.id ? 2 : 1,
                  }}>
                    <CardActionArea onClick={() => { setPicked(e); seedFormFrom(e); }}>
                      <CardContent sx={{ py: 1.25 }}>
                        <Typography variant="body2" sx={{ fontWeight: 600 }} noWrap>
                          {entryTitle(e)}
                        </Typography>
                        <Stack direction="row" spacing={0.5} sx={{ mt: 0.5, flexWrap: 'wrap', gap: 0.5 }}>
                          <Chip size="small" label={methodLabel(e.method)} variant="outlined" />
                          {e.source === 'user' && <Chip size="small" label="yours" color="secondary" variant="outlined" />}
                        </Stack>
                        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.5 }}>
                          {entrySummary(e)}
                        </Typography>
                      </CardContent>
                    </CardActionArea>
                  </Card>
                </Grid>
              ))}
            </Grid>
          )
        }
      </Paper>

      <Divider>or improvise</Divider>

      {/* Manual start form */}
      <Paper sx={{ p: 2 }}>
        <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
          <OutdoorGrillIcon sx={{ color: 'secondary.main' }} />
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>Start a cook</Typography>
        </Stack>

        {picked && (
          <Alert severity="info" sx={{ mb: 2 }}
            action={<Button color="inherit" size="small" onClick={() => setPicked(null)}>Clear</Button>}>
            Starting from <strong>{entryTitle(picked)}</strong> — targets pre-filled, edit before starting if needed.
          </Alert>
        )}

        <Grid container spacing={2}>
          <Grid size={{ xs: 12, sm: 6 }}>
            <Autocomplete
              freeSolo
              size="small"
              options={Array.from(new Set(entries.map(e => e.food))).sort()}
              inputValue={food}
              onInputChange={(_, v) => setFood(v)}
              renderInput={(params) => (
                <TextField {...params} label="Food" required placeholder="e.g. Chicken" />
              )}
            />
          </Grid>
          <Grid size={{ xs: 12, sm: 6 }}>
            <TextField fullWidth size="small" label="Cut / form"
              value={cut} onChange={e => setCut(e.target.value)}
              placeholder='e.g. "Breast, boneless"' />
          </Grid>
          <Grid size={{ xs: 12, sm: 6 }}>
            <TextField fullWidth size="small" select label="Method"
              value={method} onChange={e => setMethod(e.target.value as CookingMethod)}>
              {COOKING_METHODS.map(m => (
                <MenuItem key={m} value={m}>{METHOD_LABELS[m]}</MenuItem>
              ))}
            </TextField>
          </Grid>
          <Grid size={{ xs: 4, sm: 2 }}>
            <TextField fullWidth size="small" type="number" label="Target time (min)"
              value={targetTime} onChange={e => setTargetTime(e.target.value)} />
          </Grid>
          <Grid size={{ xs: 4, sm: 2 }}>
            <TextField fullWidth size="small" type="number" label="Target temp (°F)"
              value={targetTemp} onChange={e => setTargetTemp(e.target.value)} />
          </Grid>
          <Grid size={{ xs: 4, sm: 2 }}>
            <TextField fullWidth size="small" type="number" label="Internal target (°F)"
              value={targetInt} onChange={e => setTargetInt(e.target.value)} />
          </Grid>
          <Grid size={12}>
            <TextField fullWidth size="small" label="Notes (optional)"
              multiline rows={2}
              value={notes} onChange={e => setNotes(e.target.value)} />
          </Grid>
        </Grid>

        {err && <Typography color="error" variant="body2" sx={{ mt: 1.5 }}>{err}</Typography>}

        <Box sx={{ mt: 2, display: 'flex', justifyContent: 'flex-end' }}>
          <Button
            variant="contained" color="secondary" size="large"
            startIcon={<PlayArrowIcon />}
            onClick={start} disabled={busy || !food.trim()}
          >
            {busy ? 'Starting…' : 'Start cooking'}
          </Button>
        </Box>
      </Paper>

      {entries.length === 0 && entriesStatus === 'success' && (
        <Alert severity="info">
          The knowledge library appears empty — you can still improvise above. Add cards from the Knowledge tab to fill out the quick-pick grid.
        </Alert>
      )}
    </Stack>
  );
}
