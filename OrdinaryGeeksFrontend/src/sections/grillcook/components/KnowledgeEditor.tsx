import { useEffect, useState } from 'react';
import {
  Button, Dialog, DialogActions, DialogContent, DialogTitle, Grid2 as Grid, MenuItem,
  Stack, TextField, Typography,
} from '@mui/material';
import { COOKING_METHODS, METHOD_LABELS, type CookingMethod, type CreateKnowledgeRequest, type KnowledgeEntry } from '../types/models';

/**
 * Add/edit dialog for a knowledge card. Used in both the Knowledge browser
 * and from the Cook page's "save as my version" affordance.
 *
 * When `initial` is provided we're in edit mode; the dialog calls `onSubmit`
 * with the same shape used for create — the caller decides whether to PUT
 * or POST. Numeric fields are kept as strings while editing to avoid
 * controlled-input churn, then parsed on submit.
 */
export interface KnowledgeEditorProps {
  open: boolean;
  onClose: () => void;
  /** Initial values for edit mode. Null/undefined → add mode. */
  initial?: KnowledgeEntry | null;
  /** Called with the form values on Save. Caller does the POST/PUT. */
  onSubmit: (req: CreateKnowledgeRequest) => Promise<void>;
}

interface DraftState {
  food: string;
  cut: string;
  method: CookingMethod;
  tempF: string;
  timeMinutes: string;
  timeUnit: string;
  internalTargetF: string;
  notes: string;
}

const EMPTY: DraftState = {
  food: '', cut: '', method: 'grill',
  tempF: '', timeMinutes: '', timeUnit: '', internalTargetF: '',
  notes: '',
};

function fromEntry(e: KnowledgeEntry): DraftState {
  return {
    food:            e.food,
    cut:             e.cut ?? '',
    method:          e.method,
    tempF:           e.tempF != null ? String(e.tempF) : '',
    timeMinutes:     e.timeMinutes != null ? String(e.timeMinutes) : '',
    timeUnit:        e.timeUnit ?? '',
    internalTargetF: e.internalTargetF != null ? String(e.internalTargetF) : '',
    notes:           e.notes ?? '',
  };
}

function toRequest(d: DraftState): CreateKnowledgeRequest {
  const num = (s: string): number | null => {
    if (s.trim() === '') return null;
    const n = Number(s);
    return Number.isFinite(n) ? n : null;
  };
  const str = (s: string): string | null => {
    const t = s.trim();
    return t === '' ? null : t;
  };
  return {
    food:            d.food.trim(),
    cut:             str(d.cut),
    method:          d.method,
    tempF:           num(d.tempF),
    timeMinutes:     num(d.timeMinutes),
    timeUnit:        str(d.timeUnit),
    internalTargetF: num(d.internalTargetF),
    notes:           str(d.notes),
  };
}

export function KnowledgeEditor({ open, onClose, initial, onSubmit }: KnowledgeEditorProps) {
  const [draft, setDraft] = useState<DraftState>(EMPTY);
  const [busy, setBusy]   = useState(false);
  const [err, setErr]     = useState('');

  // Reset draft whenever the dialog opens — important because the same
  // dialog instance gets reused for add and edit at different times.
  useEffect(() => {
    if (open) {
      setDraft(initial ? fromEntry(initial) : EMPTY);
      setErr('');
      setBusy(false);
    }
  }, [open, initial]);

  const isEdit = initial != null;
  const isReadonly = initial?.source === 'system';

  const save = async () => {
    if (!draft.food.trim()) { setErr('Food is required.'); return; }
    setBusy(true); setErr('');
    try {
      await onSubmit(toRequest(draft));
      onClose();
    } catch (e) {
      setErr((e as Error).message ?? 'Save failed.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open={open} onClose={busy ? undefined : onClose} fullWidth maxWidth="sm">
      <DialogTitle>
        {isEdit ? (isReadonly ? 'Curated card (read-only)' : 'Edit card') : 'Add new card'}
      </DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {isReadonly && (
            <Typography variant="caption" color="text.secondary">
              This is a curated card from the system library. To make changes, create your own copy
              (open the card detail and choose "Save as my version").
            </Typography>
          )}
          <Grid container spacing={2}>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                fullWidth size="small" label="Food" required
                value={draft.food}
                onChange={e => setDraft({ ...draft, food: e.target.value })}
                disabled={isReadonly}
                placeholder="e.g. Chicken, Salmon, Asparagus"
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                fullWidth size="small" label="Cut / form"
                value={draft.cut}
                onChange={e => setDraft({ ...draft, cut: e.target.value })}
                disabled={isReadonly}
                placeholder='e.g. "Breast, boneless", "1.5\" steak"'
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <TextField
                fullWidth size="small" select label="Method"
                value={draft.method}
                onChange={e => setDraft({ ...draft, method: e.target.value as CookingMethod })}
                disabled={isReadonly}
              >
                {COOKING_METHODS.map(m => (
                  <MenuItem key={m} value={m}>{METHOD_LABELS[m]}</MenuItem>
                ))}
              </TextField>
            </Grid>
            <Grid size={{ xs: 6, sm: 3 }}>
              <TextField
                fullWidth size="small" label="Temp (°F)"
                type="number"
                value={draft.tempF}
                onChange={e => setDraft({ ...draft, tempF: e.target.value })}
                disabled={isReadonly}
              />
            </Grid>
            <Grid size={{ xs: 6, sm: 3 }}>
              <TextField
                fullWidth size="small" label="Internal target (°F)"
                type="number"
                value={draft.internalTargetF}
                onChange={e => setDraft({ ...draft, internalTargetF: e.target.value })}
                disabled={isReadonly}
              />
            </Grid>
            <Grid size={{ xs: 6, sm: 3 }}>
              <TextField
                fullWidth size="small" label="Time (minutes)"
                type="number"
                value={draft.timeMinutes}
                onChange={e => setDraft({ ...draft, timeMinutes: e.target.value })}
                disabled={isReadonly}
              />
            </Grid>
            <Grid size={{ xs: 6, sm: 9 }}>
              <TextField
                fullWidth size="small" label="Time unit"
                value={draft.timeUnit}
                onChange={e => setDraft({ ...draft, timeUnit: e.target.value })}
                disabled={isReadonly}
                placeholder='e.g. "per side", "per pound", "total"'
              />
            </Grid>
            <Grid size={12}>
              <TextField
                fullWidth size="small" label="Notes"
                multiline rows={3}
                value={draft.notes}
                onChange={e => setDraft({ ...draft, notes: e.target.value })}
                disabled={isReadonly}
                placeholder="Tips, doneness cues, things you learned the hard way."
              />
            </Grid>
          </Grid>
          {err && <Typography color="error" variant="body2">{err}</Typography>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={busy}>Close</Button>
        {!isReadonly && (
          <Button onClick={save} variant="contained" disabled={busy}>
            {busy ? 'Saving…' : 'Save'}
          </Button>
        )}
      </DialogActions>
    </Dialog>
  );
}
