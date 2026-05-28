import { useMemo, useState } from 'react';
import {
  Box, Button, Grid2 as Grid, IconButton, MenuItem, Paper, Stack, TextField, Typography,
  Chip, Divider,
} from '@mui/material';
import ChevronLeftIcon from '@mui/icons-material/ChevronLeft';
import ChevronRightIcon from '@mui/icons-material/ChevronRight';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckIcon from '@mui/icons-material/Check';
import CloseIcon from '@mui/icons-material/Close';
import AddIcon from '@mui/icons-material/Add';
import type { AccountabilityEntry } from '../types/models';
import { useBudgetStore } from '../store/budgetStore';
import { fmtFull } from '../lib/format';

const CATEGORIES = [
  'Dining Out', 'Shopping', 'Entertainment', 'Impulse Buy',
  'Subscription', 'Travel', 'Gambling', 'Other',
];

const DOW = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

function todayISO(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

function parseISO(s: string): Date {
  const [y, m, d] = s.split('-').map(Number);
  return new Date(y, m - 1, d);
}

function fmtDate(iso: string): string {
  return parseISO(iso).toLocaleDateString('en-US', { weekday: 'short', month: 'short', day: 'numeric', year: 'numeric' });
}

interface CalDay {
  day: number | null;
  iso: string;
  hasEntry: boolean;
  isToday: boolean;
  isSelected: boolean;
}

export function AccountabilityPage() {
  const entries = useBudgetStore(s => s.accountabilityEntries);
  const addEntry    = useBudgetStore(s => s.addAccountability);
  const updateEntry = useBudgetStore(s => s.updateAccountability);
  const removeEntry = useBudgetStore(s => s.removeAccountability);

  const now = new Date();
  const [calYear,  setCalYear]  = useState<number>(now.getFullYear());
  const [calMonth, setCalMonth] = useState<number>(now.getMonth());
  const [selectedDate, setSelectedDate] = useState<string>(todayISO());

  const calTitle = useMemo(
    () => new Date(calYear, calMonth, 1).toLocaleDateString('en-US', { month: 'long', year: 'numeric' }),
    [calYear, calMonth],
  );

  const calWeeks = useMemo<CalDay[][]>(() => {
    const today = todayISO();
    const firstDow = new Date(calYear, calMonth, 1).getDay();
    const daysInMo = new Date(calYear, calMonth + 1, 0).getDate();

    const cells: CalDay[] = [];
    for (let i = 0; i < firstDow; i++) {
      cells.push({ day: null, iso: '', hasEntry: false, isToday: false, isSelected: false });
    }
    for (let d = 1; d <= daysInMo; d++) {
      const iso = `${calYear}-${String(calMonth + 1).padStart(2, '0')}-${String(d).padStart(2, '0')}`;
      cells.push({
        day: d, iso,
        hasEntry:   entries.some(e => e.date === iso),
        isToday:    iso === today,
        isSelected: iso === selectedDate,
      });
    }
    const weeks: CalDay[][] = [];
    for (let i = 0; i < cells.length; i += 7) weeks.push(cells.slice(i, i + 7));
    return weeks;
  }, [calYear, calMonth, entries, selectedDate]);

  const selectedEntries = useMemo(
    () => entries.filter(e => e.date === selectedDate),
    [entries, selectedDate],
  );

  const totalOverspent = useMemo(() => entries.reduce((s, e) => s + e.amount, 0), [entries]);

  // ── Add form ──
  const [showAdd, setShowAdd] = useState(false);
  const [draft, setDraft] = useState<Omit<AccountabilityEntry, 'id'>>({
    date: todayISO(), amount: 0, category: '', note: '',
  });

  const openAdd = () => {
    setDraft({ date: selectedDate, amount: 0, category: '', note: '' });
    setShowAdd(true);
  };

  const submitAdd = () => {
    if (!draft.date || !(+draft.amount > 0)) return;
    addEntry({
      date: draft.date,
      amount: +draft.amount,
      category: draft.category ?? '',
      note: draft.note ?? '',
    });
    setShowAdd(false);
  };

  // ── Edit ──
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editDraft, setEditDraft] = useState<AccountabilityEntry | null>(null);
  const saveEdit = () => {
    if (!editDraft || !(+editDraft.amount > 0)) return;
    updateEntry(editDraft.id, {
      date: editDraft.date, amount: +editDraft.amount,
      category: editDraft.category, note: editDraft.note,
    });
    setEditingId(null); setEditDraft(null);
  };

  // ── Calendar nav ──
  const prevMonth = () => {
    if (calMonth === 0) { setCalMonth(11); setCalYear(y => y - 1); }
    else setCalMonth(m => m - 1);
  };
  const nextMonth = () => {
    if (calMonth === 11) { setCalMonth(0); setCalYear(y => y + 1); }
    else setCalMonth(m => m + 1);
  };
  const goToday = () => {
    setCalYear(now.getFullYear()); setCalMonth(now.getMonth()); setSelectedDate(todayISO());
  };
  const selectDay = (iso: string) => {
    if (!iso) return;
    setSelectedDate(iso);
    const d = parseISO(iso);
    setCalYear(d.getFullYear()); setCalMonth(d.getMonth());
  };

  return (
    <Stack spacing={3}>
      <Stack direction="row" alignItems="center" justifyContent="space-between">
        <Typography variant="h5">Accountability</Typography>
        <Stack direction="row" spacing={1}>
          <Chip label={`${entries.length} entries`} size="small" />
          <Chip label={`${fmtFull(totalOverspent)} tracked`} color="warning" size="small" variant="outlined" />
        </Stack>
      </Stack>

      <Grid container spacing={3}>
        {/* Calendar */}
        <Grid size={{ xs: 12, md: 7 }}>
          <Paper sx={{ p: 2 }}>
            <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ mb: 1.5 }}>
              <IconButton onClick={prevMonth}><ChevronLeftIcon /></IconButton>
              <Stack alignItems="center">
                <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>{calTitle}</Typography>
                <Button size="small" onClick={goToday}>Today</Button>
              </Stack>
              <IconButton onClick={nextMonth}><ChevronRightIcon /></IconButton>
            </Stack>

            <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(7, 1fr)', gap: 0.5 }}>
              {DOW.map(d => (
                <Box key={d} sx={{ textAlign: 'center', fontSize: 12, color: 'text.secondary', py: 0.5, fontWeight: 600 }}>
                  {d}
                </Box>
              ))}
              {calWeeks.flat().map((c, i) => (
                <Box
                  key={i}
                  onClick={() => c.day && selectDay(c.iso)}
                  sx={{
                    aspectRatio: '1 / 1',
                    display: 'flex', alignItems: 'center', justifyContent: 'center',
                    borderRadius: 1, position: 'relative',
                    cursor: c.day ? 'pointer' : 'default',
                    backgroundColor: c.isSelected ? 'primary.main'
                                    : c.isToday   ? 'action.selected'
                                    : c.hasEntry  ? '#fff3e0'
                                    : 'transparent',
                    color: c.isSelected ? 'primary.contrastText'
                          : c.day ? 'text.primary' : 'text.disabled',
                    fontWeight: c.isToday || c.isSelected ? 600 : 400,
                    border: c.hasEntry && !c.isSelected ? '1px solid #ffb74d' : '1px solid transparent',
                    '&:hover': c.day ? { backgroundColor: c.isSelected ? 'primary.dark' : 'action.hover' } : {},
                  }}
                >
                  {c.day ?? ''}
                  {c.hasEntry && !c.isSelected && (
                    <Box sx={{ position: 'absolute', bottom: 3, width: 5, height: 5, backgroundColor: 'warning.main', borderRadius: '50%' }} />
                  )}
                </Box>
              ))}
            </Box>
          </Paper>
        </Grid>

        {/* Selected-day panel */}
        <Grid size={{ xs: 12, md: 5 }}>
          <Paper sx={{ p: 2 }}>
            <Stack direction="row" alignItems="center" justifyContent="space-between" sx={{ mb: 1.5 }}>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>{fmtDate(selectedDate)}</Typography>
              {!showAdd && (
                <Button size="small" startIcon={<AddIcon />} variant="contained" onClick={openAdd}>Add</Button>
              )}
            </Stack>

            {showAdd && (
              <Box sx={{ mb: 2, p: 1.5, border: '1px dashed', borderColor: 'divider', borderRadius: 1 }}>
                <Stack spacing={1.5}>
                  <TextField size="small" label="Date" type="date" InputLabelProps={{ shrink: true }}
                    value={draft.date}
                    onChange={e => setDraft({ ...draft, date: e.target.value })} />
                  <TextField size="small" label="Amount ($)" type="number"
                    value={draft.amount || ''}
                    onChange={e => setDraft({ ...draft, amount: +e.target.value })} />
                  <TextField size="small" label="Category" select
                    value={draft.category}
                    onChange={e => setDraft({ ...draft, category: e.target.value })}>
                    <MenuItem value="">—</MenuItem>
                    {CATEGORIES.map(c => <MenuItem key={c} value={c}>{c}</MenuItem>)}
                  </TextField>
                  <TextField size="small" label="Note" multiline rows={2}
                    value={draft.note}
                    onChange={e => setDraft({ ...draft, note: e.target.value })} />
                  <Stack direction="row" spacing={1}>
                    <Button size="small" variant="contained" onClick={submitAdd}>Save</Button>
                    <Button size="small" onClick={() => setShowAdd(false)}>Cancel</Button>
                  </Stack>
                </Stack>
              </Box>
            )}

            {selectedEntries.length === 0 ? (
              <Typography color="text.secondary" sx={{ textAlign: 'center', py: 3 }}>
                No entries for this day.
              </Typography>
            ) : (
              <Stack spacing={1}>
                {selectedEntries.map(e => editingId === e.id && editDraft ? (
                  <Box key={e.id} sx={{ p: 1.5, border: '1px solid', borderColor: 'primary.main', borderRadius: 1 }}>
                    <Stack spacing={1}>
                      <TextField size="small" type="number" value={editDraft.amount}
                        onChange={ev => setEditDraft({ ...editDraft, amount: +ev.target.value })} />
                      <TextField size="small" select value={editDraft.category}
                        onChange={ev => setEditDraft({ ...editDraft, category: ev.target.value })}>
                        <MenuItem value="">—</MenuItem>
                        {CATEGORIES.map(c => <MenuItem key={c} value={c}>{c}</MenuItem>)}
                      </TextField>
                      <TextField size="small" multiline rows={2} value={editDraft.note}
                        onChange={ev => setEditDraft({ ...editDraft, note: ev.target.value })} />
                      <Stack direction="row" spacing={1}>
                        <IconButton size="small" color="primary" onClick={saveEdit}><CheckIcon /></IconButton>
                        <IconButton size="small" onClick={() => { setEditingId(null); setEditDraft(null); }}><CloseIcon /></IconButton>
                      </Stack>
                    </Stack>
                  </Box>
                ) : (
                  <Box key={e.id} sx={{ p: 1.5, border: '1px solid', borderColor: 'divider', borderRadius: 1 }}>
                    <Stack direction="row" alignItems="flex-start" justifyContent="space-between">
                      <Box sx={{ minWidth: 0 }}>
                        <Stack direction="row" alignItems="center" spacing={1}>
                          <Typography variant="subtitle2" sx={{ fontWeight: 700, color: 'warning.dark' }}>
                            {fmtFull(e.amount)}
                          </Typography>
                          {e.category && <Chip size="small" label={e.category} variant="outlined" />}
                        </Stack>
                        {e.note && <Typography variant="body2" sx={{ mt: 0.5, whiteSpace: 'pre-wrap' }}>{e.note}</Typography>}
                      </Box>
                      <Stack direction="row">
                        <IconButton size="small" onClick={() => { setEditingId(e.id); setEditDraft({ ...e }); }}><EditIcon fontSize="small" /></IconButton>
                        <IconButton size="small" color="error" onClick={() => removeEntry(e.id)}><DeleteIcon fontSize="small" /></IconButton>
                      </Stack>
                    </Stack>
                  </Box>
                ))}
              </Stack>
            )}
          </Paper>
        </Grid>
      </Grid>

      <Divider />

      <Box>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
          All Entries ({entries.length})
        </Typography>
        {entries.length === 0 ? (
          <Typography color="text.secondary">
            No accountability entries yet — log something the next time you overspend to start tracking patterns.
          </Typography>
        ) : (
          <Stack spacing={1}>
            {[...entries].sort((a, b) => b.date.localeCompare(a.date)).map(e => (
              <Paper key={e.id} sx={{ p: 1.5 }}>
                <Stack direction="row" spacing={2} alignItems="center">
                  <Box sx={{ minWidth: 100, fontSize: 13, color: 'text.secondary' }}>{fmtDate(e.date)}</Box>
                  <Typography sx={{ fontWeight: 700, color: 'warning.dark', minWidth: 90 }}>
                    {fmtFull(e.amount)}
                  </Typography>
                  {e.category && <Chip size="small" label={e.category} variant="outlined" />}
                  {e.note && <Typography variant="body2" sx={{ color: 'text.secondary', flex: 1 }} noWrap>{e.note}</Typography>}
                </Stack>
              </Paper>
            ))}
          </Stack>
        )}
      </Box>
    </Stack>
  );
}
