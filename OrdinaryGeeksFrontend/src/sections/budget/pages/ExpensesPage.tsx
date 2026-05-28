import { useState } from 'react';
import {
  Box, Button, IconButton, MenuItem, Paper, Stack, Table, TableBody, TableCell,
  TableContainer, TableFooter, TableHead, TableRow, TextField, Typography, Chip,
} from '@mui/material';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckIcon from '@mui/icons-material/Check';
import CloseIcon from '@mui/icons-material/Close';
import type { Expense, ExpenseFrequency } from '../types/models';
import { useBudgetStore, selectMonthlyPlanned, selectMonthlyUnplanned } from '../store/budgetStore';
import { fmtFull, periodLabel, toMonthly } from '../lib/format';

const EXPENSE_FREQS: ExpenseFrequency[] = ['weekly', 'biweekly', 'monthly', 'yearly', 'one-time'];

type ExpenseDraft = Omit<Expense, 'id'>;
const EMPTY: ExpenseDraft = {
  name: '', amount: 0, type: 'planned', frequency: 'monthly', dueDate: undefined,
};

// One table for planned and one for unplanned. Both share the same edit
// machinery — keyed on `editingId` which is unique across both lists.
interface ListProps {
  title: string;
  hint?: string;
  rows: Expense[];
  totalMo: number;
  totalLabel: string;
  badgeColor: 'success' | 'warning';
  editingId: string | null;
  editDraft: Expense | null;
  startEdit: (e: Expense) => void;
  cancelEdit: () => void;
  saveEdit: () => void;
  setEditDraft: (e: Expense) => void;
  remove: (id: string) => void;
}

function ExpenseList(p: ListProps) {
  if (p.rows.length === 0) {
    return (
      <Box>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>{p.title}</Typography>
        {p.hint && <Typography variant="caption" color="text.secondary">{p.hint}</Typography>}
        <Typography color="text.secondary" sx={{ mt: 1 }}>No {p.title.toLowerCase()}.</Typography>
      </Box>
    );
  }

  return (
    <Box>
      <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>{p.title}</Typography>
      {p.hint && <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1 }}>{p.hint}</Typography>}
      <TableContainer component={Paper}>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Name</TableCell>
              <TableCell align="right">Amount</TableCell>
              <TableCell>Frequency</TableCell>
              <TableCell align="right">Monthly Equiv.</TableCell>
              <TableCell align="right">Actions</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {p.rows.map(e =>
              p.editingId === e.id && p.editDraft ? (
                <TableRow key={e.id} hover sx={{ backgroundColor: 'action.hover' }}>
                  <TableCell>
                    <TextField size="small" autoFocus value={p.editDraft.name}
                      onChange={ev => p.setEditDraft({ ...p.editDraft!, name: ev.target.value })}
                      onKeyDown={ev => { if (ev.key === 'Enter') p.saveEdit(); if (ev.key === 'Escape') p.cancelEdit(); }} />
                  </TableCell>
                  <TableCell align="right">
                    <TextField size="small" type="number" value={p.editDraft.amount}
                      onChange={ev => p.setEditDraft({ ...p.editDraft!, amount: +ev.target.value })}
                      sx={{ width: 110 }} />
                  </TableCell>
                  <TableCell>
                    <TextField size="small" select value={p.editDraft.frequency}
                      onChange={ev => p.setEditDraft({ ...p.editDraft!, frequency: ev.target.value as ExpenseFrequency })}
                      sx={{ minWidth: 130 }}>
                      {EXPENSE_FREQS.map(f => <MenuItem key={f} value={f}>{periodLabel(f)}</MenuItem>)}
                    </TextField>
                  </TableCell>
                  <TableCell align="right" sx={{ fontWeight: 600, color: 'primary.main' }}>
                    {p.editDraft.frequency === 'one-time'
                      ? 'One-time'
                      : `${fmtFull(toMonthly(p.editDraft.amount, p.editDraft.frequency))}/mo`}
                  </TableCell>
                  <TableCell align="right">
                    <IconButton size="small" color="primary" onClick={p.saveEdit}><CheckIcon /></IconButton>
                    <IconButton size="small" onClick={p.cancelEdit}><CloseIcon /></IconButton>
                  </TableCell>
                </TableRow>
              ) : (
                <TableRow key={e.id} hover>
                  <TableCell sx={{ fontWeight: 500 }}>{e.name}</TableCell>
                  <TableCell align="right">{fmtFull(e.amount)}</TableCell>
                  <TableCell><Chip size="small" color={p.badgeColor} variant="outlined" label={periodLabel(e.frequency)} /></TableCell>
                  <TableCell align="right" sx={{ fontWeight: 600, color: 'primary.main' }}>
                    {e.frequency === 'one-time' ? 'One-time' : `${fmtFull(toMonthly(e.amount, e.frequency))}/mo`}
                  </TableCell>
                  <TableCell align="right">
                    <IconButton size="small" onClick={() => p.startEdit(e)}><EditIcon fontSize="small" /></IconButton>
                    <IconButton size="small" color="error" onClick={() => p.remove(e.id)}><DeleteIcon fontSize="small" /></IconButton>
                  </TableCell>
                </TableRow>
              )
            )}
          </TableBody>
          <TableFooter>
            <TableRow>
              <TableCell colSpan={3} sx={{ fontWeight: 700 }}>{p.totalLabel}</TableCell>
              <TableCell align="right" sx={{ fontWeight: 700, color: 'primary.main' }}>
                {fmtFull(p.totalMo)}/mo
              </TableCell>
              <TableCell />
            </TableRow>
          </TableFooter>
        </Table>
      </TableContainer>
    </Box>
  );
}

export function ExpensesPage() {
  const expenses = useBudgetStore(s => s.expenses);
  const planned   = expenses.filter(e => e.type === 'planned');
  const unplanned = expenses.filter(e => e.type === 'unplanned');
  const totalPlanned   = useBudgetStore(selectMonthlyPlanned);
  const totalUnplanned = useBudgetStore(selectMonthlyUnplanned);
  const addExpense    = useBudgetStore(s => s.addExpense);
  const updateExpense = useBudgetStore(s => s.updateExpense);
  const removeExpense = useBudgetStore(s => s.removeExpense);

  const [draft, setDraft] = useState<ExpenseDraft>(EMPTY);

  const submitAdd = () => {
    if (!draft.name.trim() || !draft.amount) return;
    addExpense({
      name: draft.name.trim(),
      amount: +draft.amount,
      type: draft.type,
      frequency: draft.frequency,
      ...(draft.dueDate ? { dueDate: draft.dueDate } : {}),
    });
    setDraft(EMPTY);
  };

  const [editingId, setEditingId] = useState<string | null>(null);
  const [editDraft, setEditDraft] = useState<Expense | null>(null);
  const startEdit = (e: Expense) => { setEditingId(e.id); setEditDraft({ ...e }); };
  const cancelEdit = () => { setEditingId(null); setEditDraft(null); };
  const saveEdit = () => {
    if (!editDraft || !editDraft.name.trim()) return;
    updateExpense(editDraft.id, {
      name: editDraft.name.trim(),
      amount: +editDraft.amount,
      type: editDraft.type,
      frequency: editDraft.frequency,
      dueDate: editDraft.dueDate || undefined,
    });
    cancelEdit();
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h5">Expenses</Typography>

      {/* Add card */}
      <Paper sx={{ p: 2.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>Add Expense</Typography>
        <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} alignItems="flex-end">
          <TextField label="Expense Name" placeholder="e.g. Groceries, Gym, Car repair"
            value={draft.name} onChange={e => setDraft({ ...draft, name: e.target.value })} fullWidth />
          <TextField label="Amount ($)" type="number"
            value={draft.amount || ''}
            onChange={e => setDraft({ ...draft, amount: +e.target.value })}
            sx={{ minWidth: 140 }} />
          <TextField label="Type" select value={draft.type}
            onChange={e => setDraft({ ...draft, type: e.target.value as 'planned' | 'unplanned' })}
            sx={{ minWidth: 130 }}>
            <MenuItem value="planned">Planned</MenuItem>
            <MenuItem value="unplanned">Unplanned</MenuItem>
          </TextField>
          <TextField label="Frequency" select value={draft.frequency}
            onChange={e => setDraft({ ...draft, frequency: e.target.value as ExpenseFrequency })}
            sx={{ minWidth: 140 }}>
            {EXPENSE_FREQS.map(f => <MenuItem key={f} value={f}>{periodLabel(f)}</MenuItem>)}
          </TextField>
          {draft.frequency === 'one-time' && (
            <TextField label="Due Date" type="date" InputLabelProps={{ shrink: true }}
              value={draft.dueDate ?? ''}
              onChange={e => setDraft({ ...draft, dueDate: e.target.value || undefined })}
              sx={{ minWidth: 160 }} />
          )}
          <Button variant="contained" onClick={submitAdd} sx={{ height: 56 }}>+ Add</Button>
        </Stack>
      </Paper>

      <ExpenseList
        title="Planned Expenses" rows={planned} totalMo={totalPlanned}
        totalLabel="Total Planned / month" badgeColor="success"
        editingId={editingId} editDraft={editDraft}
        startEdit={startEdit} cancelEdit={cancelEdit} saveEdit={saveEdit}
        setEditDraft={setEditDraft} remove={removeExpense} />

      <ExpenseList
        title="Unplanned / Buffer"
        hint="Add estimated amounts for irregular or unexpected costs."
        rows={unplanned} totalMo={totalUnplanned}
        totalLabel="Total Unplanned buffer / month" badgeColor="warning"
        editingId={editingId} editDraft={editDraft}
        startEdit={startEdit} cancelEdit={cancelEdit} saveEdit={saveEdit}
        setEditDraft={setEditDraft} remove={removeExpense} />
    </Stack>
  );
}
