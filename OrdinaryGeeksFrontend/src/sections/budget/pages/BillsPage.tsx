import { useState } from 'react';
import {
  Box, Button, IconButton, MenuItem, Paper, Stack, Table, TableBody, TableCell,
  TableContainer, TableFooter, TableHead, TableRow, TextField, Typography, Chip,
} from '@mui/material';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckIcon from '@mui/icons-material/Check';
import CloseIcon from '@mui/icons-material/Close';
import type { Bill, Period } from '../types/models';
import { useBudgetStore, selectMonthlyBills } from '../store/budgetStore';
import { fmtFull, periodLabel, toMonthly } from '../lib/format';

const BILL_PERIODS: Period[] = ['weekly', 'biweekly', 'monthly', 'quarterly', 'yearly'];
const NEEDS_START_DATE = (p: Period) => p === 'quarterly' || p === 'yearly' || p === 'biweekly';

type BillDraft = Omit<Bill, 'id'>;
const EMPTY_BILL: BillDraft = {
  name: '', amount: 0, interestRate: 0, balance: 0,
  frequency: 'monthly', dueDay: undefined, startDate: undefined,
};

function startHintLabel(freq: Period): string {
  if (freq === 'quarterly') return 'sets which quarter months';
  if (freq === 'yearly')    return 'sets the annual due month/day';
  return 'anchors the biweekly cycle';
}

export function BillsPage() {
  const bills      = useBudgetStore(s => s.bills);
  const totalMo    = useBudgetStore(selectMonthlyBills);
  const addBill    = useBudgetStore(s => s.addBill);
  const updateBill = useBudgetStore(s => s.updateBill);
  const removeBill = useBudgetStore(s => s.removeBill);

  const [draft, setDraft] = useState<BillDraft>(EMPTY_BILL);

  const submitAdd = () => {
    if (!draft.name.trim() || !draft.amount) return;
    addBill({
      name: draft.name.trim(),
      amount: +draft.amount,
      interestRate: +(draft.interestRate ?? 0),
      balance:      +(draft.balance ?? 0),
      frequency: draft.frequency,
      ...(draft.dueDay    ? { dueDay: +draft.dueDay } : {}),
      ...(draft.startDate ? { startDate: draft.startDate } : {}),
    });
    setDraft(EMPTY_BILL);
  };

  const [editingId, setEditingId] = useState<string | null>(null);
  const [editDraft, setEditDraft] = useState<Bill | null>(null);
  const startEdit = (b: Bill) => { setEditingId(b.id); setEditDraft({ ...b }); };
  const cancelEdit = () => { setEditingId(null); setEditDraft(null); };
  const saveEdit = () => {
    if (!editDraft || !editDraft.name.trim()) return;
    updateBill(editDraft.id, {
      name:         editDraft.name.trim(),
      amount:       +editDraft.amount,
      interestRate: +editDraft.interestRate,
      balance:      +editDraft.balance,
      frequency:    editDraft.frequency,
      dueDay:       editDraft.dueDay ? +editDraft.dueDay : undefined,
      startDate:    editDraft.startDate || undefined,
    });
    cancelEdit();
  };

  const monthlyInterestFor = (balance: number, apr: number) =>
    balance > 0 && apr > 0 ? (balance * (apr / 100)) / 12 : 0;

  return (
    <Stack spacing={3}>
      <Typography variant="h5">Bills &amp; Debts</Typography>

      {/* Add card */}
      <Paper sx={{ p: 2.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>Add Bill</Typography>

        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems="flex-end" sx={{ mb: 2 }}>
          <TextField label="Bill Name" placeholder="e.g. Rent, Car Loan, Credit Card"
            value={draft.name} onChange={e => setDraft({ ...draft, name: e.target.value })}
            fullWidth />
          <TextField label="Payment ($)" type="number"
            value={draft.amount || ''}
            onChange={e => setDraft({ ...draft, amount: +e.target.value })}
            sx={{ minWidth: 140 }} />
          <TextField label="Frequency" select
            value={draft.frequency}
            onChange={e => setDraft({ ...draft, frequency: e.target.value as Period })}
            sx={{ minWidth: 160 }}>
            {BILL_PERIODS.map(p => <MenuItem key={p} value={p}>{periodLabel(p)}</MenuItem>)}
          </TextField>
        </Stack>

        <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} alignItems="flex-end">
          <TextField label="Interest Rate (APR %)" type="number"
            inputProps={{ min: 0, max: 100, step: 0.01 }}
            value={draft.interestRate || ''}
            onChange={e => setDraft({ ...draft, interestRate: +e.target.value })}
            sx={{ minWidth: 160 }} />
          <TextField label="Outstanding Balance ($)" type="number"
            value={draft.balance || ''}
            onChange={e => setDraft({ ...draft, balance: +e.target.value })}
            sx={{ minWidth: 180 }} />
          <TextField label="Due Day of Month" type="number" placeholder="1–31"
            inputProps={{ min: 1, max: 31 }}
            value={draft.dueDay ?? ''}
            onChange={e => setDraft({ ...draft, dueDay: e.target.value === '' ? undefined : +e.target.value })}
            sx={{ minWidth: 140 }} />
          {NEEDS_START_DATE(draft.frequency) && (
            <TextField label={`Start Date — ${startHintLabel(draft.frequency)}`} type="date"
              InputLabelProps={{ shrink: true }}
              value={draft.startDate ?? ''}
              onChange={e => setDraft({ ...draft, startDate: e.target.value || undefined })}
              sx={{ minWidth: 200 }} />
          )}
          <Button variant="contained" onClick={submitAdd} sx={{ height: 56 }}>+ Add</Button>
        </Stack>
        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 1 }}>
          Due Day places monthly bills in the correct week. Start Date anchors quarterly, yearly, and biweekly schedules.
        </Typography>
      </Paper>

      {/* List */}
      {bills.length === 0 ? (
        <Typography color="text.secondary">No bills added yet.</Typography>
      ) : (
        <TableContainer component={Paper}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Bill</TableCell>
                <TableCell align="right">Payment</TableCell>
                <TableCell>Freq.</TableCell>
                <TableCell align="right">Monthly</TableCell>
                <TableCell align="right">APR</TableCell>
                <TableCell align="right">Balance</TableCell>
                <TableCell align="right">Mo. Interest</TableCell>
                <TableCell>Due Day</TableCell>
                <TableCell>Start Date</TableCell>
                <TableCell align="right">Actions</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {bills.map(b =>
                editingId === b.id && editDraft ? (
                  <TableRow key={b.id} hover sx={{ backgroundColor: 'action.hover' }}>
                    <TableCell>
                      <TextField size="small" autoFocus value={editDraft.name}
                        onChange={e => setEditDraft({ ...editDraft, name: e.target.value })}
                        onKeyDown={e => { if (e.key === 'Enter') saveEdit(); if (e.key === 'Escape') cancelEdit(); }} />
                    </TableCell>
                    <TableCell align="right">
                      <TextField size="small" type="number" value={editDraft.amount}
                        onChange={e => setEditDraft({ ...editDraft, amount: +e.target.value })}
                        sx={{ width: 100 }} />
                    </TableCell>
                    <TableCell>
                      <TextField size="small" select value={editDraft.frequency}
                        onChange={e => setEditDraft({ ...editDraft, frequency: e.target.value as Period })}
                        sx={{ minWidth: 120 }}>
                        {BILL_PERIODS.map(p => <MenuItem key={p} value={p}>{periodLabel(p)}</MenuItem>)}
                      </TextField>
                    </TableCell>
                    <TableCell align="right" sx={{ fontWeight: 600, color: 'primary.main' }}>
                      {fmtFull(toMonthly(editDraft.amount, editDraft.frequency))}
                    </TableCell>
                    <TableCell align="right">
                      <TextField size="small" type="number"
                        inputProps={{ min: 0, max: 100, step: 0.01 }}
                        value={editDraft.interestRate}
                        onChange={e => setEditDraft({ ...editDraft, interestRate: +e.target.value })}
                        sx={{ width: 80 }} />
                    </TableCell>
                    <TableCell align="right">
                      <TextField size="small" type="number" value={editDraft.balance}
                        onChange={e => setEditDraft({ ...editDraft, balance: +e.target.value })}
                        sx={{ width: 100 }} />
                    </TableCell>
                    <TableCell align="right" sx={{ color: 'warning.main' }}>
                      {fmtFull(monthlyInterestFor(+editDraft.balance, +editDraft.interestRate))}
                    </TableCell>
                    <TableCell>
                      <TextField size="small" type="number" placeholder="—"
                        inputProps={{ min: 1, max: 31 }}
                        value={editDraft.dueDay ?? ''}
                        onChange={e => setEditDraft({ ...editDraft, dueDay: e.target.value === '' ? undefined : +e.target.value })}
                        sx={{ width: 70 }} />
                    </TableCell>
                    <TableCell>
                      {NEEDS_START_DATE(editDraft.frequency) ? (
                        <TextField size="small" type="date" InputLabelProps={{ shrink: true }}
                          value={editDraft.startDate ?? ''}
                          onChange={e => setEditDraft({ ...editDraft, startDate: e.target.value || undefined })}
                          sx={{ width: 150 }} />
                      ) : <Box sx={{ color: 'text.disabled' }}>—</Box>}
                    </TableCell>
                    <TableCell align="right">
                      <IconButton size="small" color="primary" onClick={saveEdit}><CheckIcon /></IconButton>
                      <IconButton size="small" onClick={cancelEdit}><CloseIcon /></IconButton>
                    </TableCell>
                  </TableRow>
                ) : (
                  <TableRow key={b.id} hover>
                    <TableCell sx={{ fontWeight: 500 }}>{b.name}</TableCell>
                    <TableCell align="right">{fmtFull(b.amount)}</TableCell>
                    <TableCell><Chip size="small" label={periodLabel(b.frequency)} /></TableCell>
                    <TableCell align="right" sx={{ fontWeight: 600, color: 'primary.main' }}>
                      {fmtFull(toMonthly(b.amount, b.frequency))}
                    </TableCell>
                    <TableCell align="right">{b.interestRate > 0 ? `${b.interestRate}%` : '—'}</TableCell>
                    <TableCell align="right">{b.balance > 0 ? fmtFull(b.balance) : '—'}</TableCell>
                    <TableCell align="right" sx={{ color: 'warning.main' }}>
                      {b.balance > 0 && b.interestRate > 0
                        ? fmtFull(monthlyInterestFor(b.balance, b.interestRate))
                        : '—'}
                    </TableCell>
                    <TableCell>{b.dueDay ? `Day ${b.dueDay}` : '—'}</TableCell>
                    <TableCell>
                      {b.startDate && NEEDS_START_DATE(b.frequency)
                        ? new Date(b.startDate + 'T00:00:00').toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })
                        : '—'}
                    </TableCell>
                    <TableCell align="right">
                      <IconButton size="small" onClick={() => startEdit(b)}><EditIcon fontSize="small" /></IconButton>
                      <IconButton size="small" color="error" onClick={() => removeBill(b.id)}><DeleteIcon fontSize="small" /></IconButton>
                    </TableCell>
                  </TableRow>
                )
              )}
            </TableBody>
            <TableFooter>
              <TableRow>
                <TableCell colSpan={3} sx={{ fontWeight: 700 }}>Total Monthly Bills</TableCell>
                <TableCell align="right" sx={{ fontWeight: 700, color: 'primary.main' }}>
                  {fmtFull(totalMo)}/mo
                </TableCell>
                <TableCell colSpan={6} />
              </TableRow>
            </TableFooter>
          </Table>
        </TableContainer>
      )}
    </Stack>
  );
}
