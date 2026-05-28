import { useState } from 'react';
import {
  Box, Button, IconButton, MenuItem, Paper, Stack, Table, TableBody, TableCell,
  TableContainer, TableFooter, TableHead, TableRow, TextField, Typography, Chip,
} from '@mui/material';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckIcon from '@mui/icons-material/Check';
import CloseIcon from '@mui/icons-material/Close';
import type { Income, Period } from '../types/models';
import { useBudgetStore, selectMonthlyIncome } from '../store/budgetStore';
import { fmtFull, periodLabel, toMonthly } from '../lib/format';

const INCOME_PERIODS: Period[] = ['weekly', 'biweekly', 'monthly', 'yearly'];

export function IncomePage() {
  const incomes      = useBudgetStore(s => s.incomes);
  const total        = useBudgetStore(selectMonthlyIncome);
  const addIncome    = useBudgetStore(s => s.addIncome);
  const updateIncome = useBudgetStore(s => s.updateIncome);
  const removeIncome = useBudgetStore(s => s.removeIncome);

  // ── Add form ──
  const [draft, setDraft] = useState<Omit<Income, 'id'>>({
    name: '', amount: 0, period: 'monthly',
  });

  const submitAdd = () => {
    if (!draft.name.trim() || !draft.amount) return;
    addIncome({ name: draft.name.trim(), amount: +draft.amount, period: draft.period });
    setDraft({ name: '', amount: 0, period: 'monthly' });
  };

  // ── Edit state ──
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editDraft, setEditDraft] = useState<Income | null>(null);

  const startEdit = (inc: Income) => { setEditingId(inc.id); setEditDraft({ ...inc }); };
  const cancelEdit = () => { setEditingId(null); setEditDraft(null); };
  const saveEdit = () => {
    if (!editDraft || !editDraft.name.trim()) return;
    updateIncome(editDraft.id, {
      name: editDraft.name.trim(),
      amount: +editDraft.amount,
      period: editDraft.period,
    });
    cancelEdit();
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h5">Income Sources</Typography>

      {/* Add card */}
      <Paper sx={{ p: 2.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>Add Income</Typography>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems="flex-end">
          <TextField
            label="Source Name"
            placeholder="e.g. Salary, Freelance"
            value={draft.name}
            onChange={e => setDraft({ ...draft, name: e.target.value })}
            fullWidth
          />
          <TextField
            label="Amount ($)"
            type="number"
            value={draft.amount || ''}
            onChange={e => setDraft({ ...draft, amount: +e.target.value })}
            sx={{ minWidth: 140 }}
          />
          <TextField
            label="Period" select
            value={draft.period}
            onChange={e => setDraft({ ...draft, period: e.target.value as Period })}
            sx={{ minWidth: 160 }}
          >
            {INCOME_PERIODS.map(p => (
              <MenuItem key={p} value={p}>{periodLabel(p)}</MenuItem>
            ))}
          </TextField>
          <Button variant="contained" onClick={submitAdd} sx={{ height: 56 }}>+ Add</Button>
        </Stack>
      </Paper>

      {/* List */}
      {incomes.length === 0 ? (
        <Typography color="text.secondary">No income sources added yet.</Typography>
      ) : (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Source</TableCell>
                <TableCell align="right">Amount</TableCell>
                <TableCell>Period</TableCell>
                <TableCell align="right">Monthly Equiv.</TableCell>
                <TableCell align="right">Actions</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {incomes.map(inc =>
                editingId === inc.id && editDraft ? (
                  <TableRow key={inc.id} hover sx={{ backgroundColor: 'action.hover' }}>
                    <TableCell>
                      <TextField
                        size="small" autoFocus
                        value={editDraft.name}
                        onChange={e => setEditDraft({ ...editDraft, name: e.target.value })}
                        onKeyDown={e => { if (e.key === 'Enter') saveEdit(); if (e.key === 'Escape') cancelEdit(); }}
                        fullWidth
                      />
                    </TableCell>
                    <TableCell align="right">
                      <TextField
                        size="small" type="number"
                        value={editDraft.amount}
                        onChange={e => setEditDraft({ ...editDraft, amount: +e.target.value })}
                        onKeyDown={e => { if (e.key === 'Enter') saveEdit(); if (e.key === 'Escape') cancelEdit(); }}
                        sx={{ width: 120 }}
                      />
                    </TableCell>
                    <TableCell>
                      <TextField
                        size="small" select
                        value={editDraft.period}
                        onChange={e => setEditDraft({ ...editDraft, period: e.target.value as Period })}
                        sx={{ minWidth: 130 }}
                      >
                        {INCOME_PERIODS.map(p => <MenuItem key={p} value={p}>{periodLabel(p)}</MenuItem>)}
                      </TextField>
                    </TableCell>
                    <TableCell align="right">
                      <Box sx={{ fontWeight: 600, color: 'primary.main' }}>
                        {fmtFull(toMonthly(editDraft.amount, editDraft.period))}/mo
                      </Box>
                    </TableCell>
                    <TableCell align="right">
                      <IconButton size="small" color="primary" onClick={saveEdit} title="Save"><CheckIcon /></IconButton>
                      <IconButton size="small" onClick={cancelEdit} title="Cancel"><CloseIcon /></IconButton>
                    </TableCell>
                  </TableRow>
                ) : (
                  <TableRow key={inc.id} hover>
                    <TableCell sx={{ fontWeight: 500 }}>{inc.name}</TableCell>
                    <TableCell align="right">{fmtFull(inc.amount)}</TableCell>
                    <TableCell><Chip size="small" label={periodLabel(inc.period)} /></TableCell>
                    <TableCell align="right" sx={{ fontWeight: 600, color: 'primary.main' }}>
                      {fmtFull(toMonthly(inc.amount, inc.period))}/mo
                    </TableCell>
                    <TableCell align="right">
                      <IconButton size="small" onClick={() => startEdit(inc)} title="Edit"><EditIcon fontSize="small" /></IconButton>
                      <IconButton size="small" onClick={() => removeIncome(inc.id)} title="Remove" color="error"><DeleteIcon fontSize="small" /></IconButton>
                    </TableCell>
                  </TableRow>
                )
              )}
            </TableBody>
            <TableFooter>
              <TableRow>
                <TableCell colSpan={3} sx={{ fontWeight: 700, color: 'text.primary' }}>
                  Total Monthly Income
                </TableCell>
                <TableCell align="right" sx={{ fontWeight: 700, color: 'primary.main' }}>
                  {fmtFull(total)}/mo
                </TableCell>
                <TableCell />
              </TableRow>
            </TableFooter>
          </Table>
        </TableContainer>
      )}
    </Stack>
  );
}
