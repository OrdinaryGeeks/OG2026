import { useMemo, useState } from 'react';
import {
  Box, Button, ButtonGroup, Chip, Grid2 as Grid, IconButton, MenuItem, Paper, Stack,
  Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField,
  Typography, Tooltip, Alert, ToggleButton, ToggleButtonGroup, Collapse,
} from '@mui/material';
import LockIcon from '@mui/icons-material/Lock';
import LockOpenIcon from '@mui/icons-material/LockOpen';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import RadioButtonUncheckedIcon from '@mui/icons-material/RadioButtonUnchecked';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import ExpandLessIcon from '@mui/icons-material/ExpandLess';
import RestartAltIcon from '@mui/icons-material/RestartAlt';
import AddIcon from '@mui/icons-material/Add';
import EditIcon from '@mui/icons-material/Edit';

import { useBudgetStore } from '../store/budgetStore';
import { useWeeklyViewStore } from '../store/weeklyViewStore';
import {
  computeWeekRows, fmtShort, toISO,
  type WeekRow, type DueItem,
} from '../lib/weeklyCompute';
import { fmt, fmtFull } from '../lib/format';

// ── Week presets ──────────────────────────────────────────────────────────
const WEEK_PRESETS: { label: string; value: number }[] = [
  { label: '3 mo', value: 13 }, { label: '6 mo', value: 26 },
  { label: '1 yr', value: 52 }, { label: '2 yr', value: 104 },
  { label: '5 yr', value: 260 },
];

// ── A single due item row inside a week card ───────────────────────────────
interface DueRowProps {
  item: DueItem;
  weekKey: string;
}
function DueRow({ item, weekKey }: DueRowProps) {
  const planned   = useWeeklyViewStore(s => s.weekPlan[weekKey]?.[item.key] !== false);
  const locked    = useWeeklyViewStore(s => (s.lockedItems[weekKey] ?? []).includes(item.key));
  const toggleItem    = useWeeklyViewStore(s => s.toggleItem);
  const lockItem      = useWeeklyViewStore(s => s.lockItem);
  const unlockItem    = useWeeklyViewStore(s => s.unlockItem);
  const markItemPaid  = useWeeklyViewStore(s => s.markItemPaid);
  const markItemDone  = useWeeklyViewStore(s => s.markItemDone);

  const skipped = !planned && item.itemType !== 'accountability';

  return (
    <TableRow
      hover
      sx={{
        opacity: item.paidOff ? 0.4 : 1,
        textDecoration: skipped ? 'line-through' : 'none',
        color: skipped ? 'text.disabled' : 'text.primary',
        '& td': { fontSize: 13 },
      }}
    >
      <TableCell sx={{ width: 32 }}>
        {item.itemType === 'accountability' ? (
          <Tooltip title="Accountability — always counts"><RadioButtonUncheckedIcon fontSize="small" color="disabled" /></Tooltip>
        ) : item.paidOff ? (
          <Tooltip title="Paid off"><CheckCircleIcon fontSize="small" color="disabled" /></Tooltip>
        ) : (
          <IconButton
            size="small"
            onClick={() => toggleItem(weekKey, item.key)}
            disabled={locked}
            title={planned ? 'Will pay this week' : 'Skip / defer to next week'}
            sx={{ p: 0.25 }}
          >
            {planned
              ? <CheckCircleIcon fontSize="small" color="success" />
              : <RadioButtonUncheckedIcon fontSize="small" />}
          </IconButton>
        )}
      </TableCell>
      <TableCell sx={{ width: 88 }}>
        {fmtShort(item.dueDate)}
        {item.isDeferred && <Chip label="deferred" size="small" color="warning" variant="outlined" sx={{ ml: 0.5, height: 16, fontSize: 10 }} />}
      </TableCell>
      <TableCell>
        {item.name}
        {item.isDebt && item.debtBalanceAfter !== undefined && !item.paidOff && (
          <Typography variant="caption" color="text.secondary" sx={{ display: 'block', fontSize: 11 }}>
            balance after: {fmt(item.debtBalanceAfter)}
          </Typography>
        )}
      </TableCell>
      <TableCell align="right" sx={{ fontWeight: 500, fontVariantNumeric: 'tabular-nums' }}>
        {item.paidOff ? '—' : fmtFull(item.amount)}
      </TableCell>
      <TableCell align="right" sx={{ width: 140 }}>
        {item.itemType !== 'accountability' && !item.paidOff && (
          <Stack direction="row" spacing={0.25} justifyContent="flex-end">
            <Tooltip title={locked ? 'Unlock' : 'Lock decision'}>
              <IconButton size="small" onClick={() => locked ? unlockItem(weekKey, item.key) : lockItem(weekKey, item.key)} sx={{ p: 0.25 }}>
                {locked ? <LockIcon fontSize="small" color="primary" /> : <LockOpenIcon fontSize="small" />}
              </IconButton>
            </Tooltip>
            <Tooltip title="Mark as already paid (locks + counted)">
              <IconButton size="small" onClick={() => markItemPaid(weekKey, item.key)} sx={{ p: 0.25 }}>
                <CheckCircleIcon fontSize="small" />
              </IconButton>
            </Tooltip>
            <Tooltip title="Mark done outside cash flow (debt reduces, cash doesn't)">
              <IconButton size="small" onClick={() => markItemDone(weekKey, item.key)} sx={{ p: 0.25 }}>
                <EditIcon fontSize="small" />
              </IconButton>
            </Tooltip>
          </Stack>
        )}
      </TableCell>
    </TableRow>
  );
}

// Stable empty fallbacks — returning a fresh `[]`/`{}` from a zustand selector
// makes useSyncExternalStore see a new snapshot every render → infinite loop.
const EMPTY_ARR: string[] = [];
const EMPTY_BAL_OV: Record<string, number> = {};

// ── Per-week card ─────────────────────────────────────────────────────────
interface WeekCardProps { week: WeekRow; }
function WeekCard({ week }: WeekCardProps) {
  const wk = week.weekKey;
  const bills        = useBudgetStore(s => s.bills);
  const debtBills    = useMemo(() => bills.filter(b => b.balance > 0), [bills]);
  const addAlloc     = useBudgetStore(s => s.addAllocation);

  const balanceOverrides = useBudgetStore(s => s.balanceOverrides[wk] ?? EMPTY_BAL_OV);
  const saveBalOv  = useBudgetStore(s => s.saveBalanceOverride);
  const clearBalOv = useBudgetStore(s => s.clearBalanceOverride);

  const cashOverride   = useBudgetStore(s => s.cashOverrides[wk]);
  const saveCashOv = useBudgetStore(s => s.saveCashOverride);
  const clearCashOv = useBudgetStore(s => s.clearCashOverride);

  const markedPaid = useWeeklyViewStore(s => s.markedPaid[wk] ?? EMPTY_ARR);
  const markedDone = useWeeklyViewStore(s => s.markedDone[wk] ?? EMPTY_ARR);
  const lockedArr  = useWeeklyViewStore(s => s.lockedItems[wk] ?? EMPTY_ARR);
  const lockedSet  = useMemo(() => new Set(lockedArr), [lockedArr]);
  const lockWeek   = useWeeklyViewStore(s => s.lockWeek);
  const unlockWeek = useWeeklyViewStore(s => s.unlockWeek);
  const payAllUnlocked   = useWeeklyViewStore(s => s.payAllUnlocked);
  const deferAllUnlocked = useWeeklyViewStore(s => s.deferAllUnlocked);
  const unmarkItemPaid   = useWeeklyViewStore(s => s.unmarkItemPaid);
  const unmarkItemDone   = useWeeklyViewStore(s => s.unmarkItemDone);

  const activeDues = useMemo(
    () => week.dues.filter(i => !markedPaid.includes(i.key) && !markedDone.includes(i.key)),
    [week.dues, markedPaid, markedDone],
  );
  const paidDues = useMemo(() => week.dues.filter(i => markedPaid.includes(i.key)), [week.dues, markedPaid]);
  const doneDues = useMemo(() => week.dues.filter(i => markedDone.includes(i.key)), [week.dues, markedDone]);

  const payable = useMemo(
    () => week.dues.filter(i => !i.paidOff && i.itemType !== 'accountability'),
    [week.dues],
  );
  const isWeekFullyLocked = payable.length > 0 && payable.every(i => lockedSet.has(i.key));

  // ── Sub-form state ──
  const [showPaid, setShowPaid] = useState(false);
  const [showDone, setShowDone] = useState(false);
  const [showExtraPay, setShowExtraPay] = useState(false);
  const [extraAmt, setExtraAmt] = useState(0);
  const [extraDebtId, setExtraDebtId] = useState('');

  const [showCorrection, setShowCorrection] = useState(false);
  const [corrBillId, setCorrBillId] = useState('');
  const [corrAmt, setCorrAmt] = useState(0);

  const [showCashCorr, setShowCashCorr] = useState(false);
  const [cashAmt, setCashAmt] = useState<number>(week.runningBalance);

  const applyExtra = () => {
    if (!extraAmt || extraAmt <= 0 || !extraDebtId) return;
    const bill = bills.find(b => b.id === extraDebtId);
    addAlloc({
      debtId: extraDebtId,
      date: toISO(week.payday),
      amount: +extraAmt,
      label: `Surplus → ${bill?.name ?? 'Debt'}`,
    });
    setShowExtraPay(false); setExtraAmt(0); setExtraDebtId('');
  };

  const saveCorr = () => {
    if (!corrBillId || corrAmt < 0) return;
    saveBalOv(wk, corrBillId, +corrAmt);
    setShowCorrection(false); setCorrBillId(''); setCorrAmt(0);
  };

  const saveCashCorr = () => {
    saveCashOv(wk, +cashAmt);
    setShowCashCorr(false);
  };

  const balanceOk = week.runningBalance >= 0;

  return (
    <Paper sx={{ p: 2, mb: 1.5 }}>
      {/* Header */}
      <Stack direction="row" justifyContent="space-between" alignItems="flex-start" sx={{ mb: 1.5 }}>
        <Box>
          <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{week.label}</Typography>
          <Stack direction="row" spacing={1} sx={{ mt: 0.5 }}>
            <Chip label={`Income ${fmtFull(week.totalIncome)}`}    size="small" color="success" variant="outlined" />
            <Chip label={`Planned ${fmtFull(week.totalPlanned)}`}  size="small" color="error"   variant="outlined" />
            {week.totalDeferred > 0 && (
              <Chip label={`Deferred ${fmtFull(week.totalDeferred)}`} size="small" color="warning" variant="outlined" />
            )}
          </Stack>
        </Box>
        <Box sx={{ textAlign: 'right' }}>
          <Typography variant="caption" color="text.secondary">Running Balance</Typography>
          <Typography
            variant="h6"
            sx={{ fontWeight: 700, color: balanceOk ? 'success.main' : 'error.main', fontVariantNumeric: 'tabular-nums' }}
          >
            {fmtFull(week.runningBalance)}
          </Typography>
          <Stack direction="row" spacing={0.5} justifyContent="flex-end">
            <Button size="small" onClick={() => { setCashAmt(week.runningBalance); setShowCashCorr(s => !s); }}>
              {cashOverride !== undefined ? 'Edit override' : 'Correct'}
            </Button>
          </Stack>
        </Box>
      </Stack>

      {cashOverride !== undefined && (
        <Alert severity="info" sx={{ py: 0.5, mb: 1 }}
          action={<Button size="small" onClick={() => clearCashOv(wk)}>Remove</Button>}
        >
          Cash balance overridden for this week: {fmtFull(cashOverride)}
        </Alert>
      )}

      <Collapse in={showCashCorr}>
        <Stack direction="row" spacing={1} sx={{ mb: 1.5 }} alignItems="center">
          <TextField size="small" type="number" label="Actual cash on hand"
            value={cashAmt} onChange={e => setCashAmt(+e.target.value)} />
          <Button size="small" variant="contained" onClick={saveCashCorr}>Save</Button>
          <Button size="small" onClick={() => setShowCashCorr(false)}>Cancel</Button>
        </Stack>
      </Collapse>

      {/* Income summary line */}
      {week.incomes.length > 0 && (
        <Box sx={{ mb: 1.5, p: 1, backgroundColor: '#e8f5e9', borderRadius: 1 }}>
          {week.incomes.map(i => (
            <Typography key={i.key} variant="caption" sx={{ display: 'inline-block', mr: 2 }}>
              <strong>{fmtShort(i.date)}</strong> · {i.name} <span style={{ color: '#2e7d32', fontWeight: 600 }}>{fmtFull(i.amount)}</span>
            </Typography>
          ))}
        </Box>
      )}

      {/* Active dues */}
      {activeDues.length > 0 ? (
        <TableContainer>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell sx={{ width: 32, py: 0.5 }} />
                <TableCell sx={{ py: 0.5 }}>Date</TableCell>
                <TableCell sx={{ py: 0.5 }}>Item</TableCell>
                <TableCell sx={{ py: 0.5 }} align="right">Amount</TableCell>
                <TableCell sx={{ py: 0.5 }} align="right">Actions</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {activeDues.map(item => <DueRow key={item.key} item={item} weekKey={wk} />)}
            </TableBody>
          </Table>
        </TableContainer>
      ) : (
        week.dues.length === 0 && (
          <Typography variant="caption" color="text.secondary">No bills or expenses due this week.</Typography>
        )
      )}

      {/* Bulk actions */}
      {activeDues.length > 0 && (
        <Stack direction="row" spacing={1} sx={{ mt: 1.5, flexWrap: 'wrap', gap: 1 }}>
          <Button size="small" variant="outlined"
            onClick={() => payAllUnlocked(wk, activeDues.map(d => d.key))}>Pay all</Button>
          <Button size="small" variant="outlined"
            onClick={() => deferAllUnlocked(wk, activeDues.map(d => d.key))}>Defer all</Button>
          {isWeekFullyLocked
            ? <Button size="small" onClick={() => unlockWeek(wk)} startIcon={<LockOpenIcon />}>Unlock week</Button>
            : <Button size="small" onClick={() => lockWeek(wk, payable.map(p => p.key))} startIcon={<LockIcon />}>Lock week</Button>
          }
          <Button size="small" startIcon={<AddIcon />} onClick={() => setShowExtraPay(s => !s)}>Extra payment</Button>
          {debtBills.length > 0 && (
            <Button size="small" startIcon={<EditIcon />} onClick={() => setShowCorrection(s => !s)}>Correct debt balance</Button>
          )}
        </Stack>
      )}

      {/* Extra payment form */}
      <Collapse in={showExtraPay}>
        <Box sx={{ mt: 1.5, p: 1.5, border: '1px dashed', borderColor: 'divider', borderRadius: 1 }}>
          <Stack direction="row" spacing={1} alignItems="flex-end">
            <TextField size="small" type="number" label="Amount"
              value={extraAmt || ''} onChange={e => setExtraAmt(+e.target.value)} />
            <TextField size="small" select label="Toward debt" value={extraDebtId}
              onChange={e => setExtraDebtId(e.target.value)} sx={{ minWidth: 180 }}>
              <MenuItem value="">— select —</MenuItem>
              {debtBills.map(b => <MenuItem key={b.id} value={b.id}>{b.name}</MenuItem>)}
            </TextField>
            <Button size="small" variant="contained" onClick={applyExtra}>Add</Button>
            <Button size="small" onClick={() => setShowExtraPay(false)}>Cancel</Button>
          </Stack>
        </Box>
      </Collapse>

      {/* Correction form */}
      <Collapse in={showCorrection}>
        <Box sx={{ mt: 1.5, p: 1.5, border: '1px dashed', borderColor: 'divider', borderRadius: 1 }}>
          <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1 }}>
            Set the actual current balance — overrides projection from this week onward.
          </Typography>
          <Stack direction="row" spacing={1} alignItems="flex-end">
            <TextField size="small" select label="Debt" value={corrBillId}
              onChange={e => setCorrBillId(e.target.value)} sx={{ minWidth: 180 }}>
              <MenuItem value="">— select —</MenuItem>
              {debtBills.map(b => <MenuItem key={b.id} value={b.id}>{b.name}</MenuItem>)}
            </TextField>
            <TextField size="small" type="number" label="Balance"
              value={corrAmt || ''} onChange={e => setCorrAmt(+e.target.value)} />
            <Button size="small" variant="contained" onClick={saveCorr}>Save</Button>
            <Button size="small" onClick={() => setShowCorrection(false)}>Cancel</Button>
          </Stack>
          {Object.keys(balanceOverrides).length > 0 && (
            <Stack direction="row" spacing={0.5} sx={{ mt: 1, flexWrap: 'wrap', gap: 0.5 }}>
              {Object.entries(balanceOverrides).map(([bid, b]) => {
                const bill = bills.find(x => x.id === bid);
                return (
                  <Chip key={bid} size="small" label={`${bill?.name ?? bid}: ${fmt(b)}`}
                    onDelete={() => clearBalOv(wk, bid)} />
                );
              })}
            </Stack>
          )}
        </Box>
      </Collapse>

      {/* Paid & Done sections */}
      {paidDues.length > 0 && (
        <Box sx={{ mt: 1.5, borderTop: '1px solid', borderColor: 'divider', pt: 1 }}>
          <Button size="small" onClick={() => setShowPaid(s => !s)}
            endIcon={showPaid ? <ExpandLessIcon /> : <ExpandMoreIcon />}>
            ✓ Paid ({paidDues.length}) — {fmtFull(paidDues.reduce((s, i) => s + i.amount, 0))}
          </Button>
          <Collapse in={showPaid}>
            <TableContainer>
              <Table size="small">
                <TableBody>
                  {paidDues.map(i => (
                    <TableRow key={i.key} sx={{ '& td': { fontSize: 12, color: 'text.secondary' } }}>
                      <TableCell sx={{ width: 32 }}><CheckCircleIcon fontSize="small" color="success" /></TableCell>
                      <TableCell>{fmtShort(i.dueDate)}</TableCell>
                      <TableCell>{i.name}</TableCell>
                      <TableCell align="right">{fmtFull(i.amount)}</TableCell>
                      <TableCell align="right">
                        <Button size="small" onClick={() => unmarkItemPaid(wk, i.key)}>Undo</Button>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Collapse>
        </Box>
      )}

      {doneDues.length > 0 && (
        <Box sx={{ mt: 1, borderTop: '1px solid', borderColor: 'divider', pt: 1 }}>
          <Button size="small" onClick={() => setShowDone(s => !s)}
            endIcon={showDone ? <ExpandLessIcon /> : <ExpandMoreIcon />}>
            ⊘ Done outside cash flow ({doneDues.length})
          </Button>
          <Collapse in={showDone}>
            <TableContainer>
              <Table size="small">
                <TableBody>
                  {doneDues.map(i => (
                    <TableRow key={i.key} sx={{ '& td': { fontSize: 12, color: 'text.secondary' } }}>
                      <TableCell sx={{ width: 32 }}><EditIcon fontSize="small" /></TableCell>
                      <TableCell>{fmtShort(i.dueDate)}</TableCell>
                      <TableCell>{i.name}</TableCell>
                      <TableCell align="right">{fmtFull(i.amount)}</TableCell>
                      <TableCell align="right">
                        <Button size="small" onClick={() => unmarkItemDone(wk, i.key)}>Undo</Button>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Collapse>
        </Box>
      )}
    </Paper>
  );
}

// ── Page ──────────────────────────────────────────────────────────────────
export function CashFlowPage() {
  const incomes  = useBudgetStore(s => s.incomes);
  const bills    = useBudgetStore(s => s.bills);
  const expenses = useBudgetStore(s => s.expenses);
  const allocations           = useBudgetStore(s => s.allocations);
  const accountabilityEntries = useBudgetStore(s => s.accountabilityEntries);
  const balanceOverrides      = useBudgetStore(s => s.balanceOverrides);
  const cashOverrides         = useBudgetStore(s => s.cashOverrides);

  const startingBalance = useWeeklyViewStore(s => s.startingBalance);
  const startDateStr    = useWeeklyViewStore(s => s.startDateStr);
  const numWeeks        = useWeeklyViewStore(s => s.numWeeks);
  const biAnchorStr     = useWeeklyViewStore(s => s.biAnchorStr);
  const weekPlan        = useWeeklyViewStore(s => s.weekPlan);
  const markedDone      = useWeeklyViewStore(s => s.markedDone);
  const setStartingBalance = useWeeklyViewStore(s => s.setStartingBalance);
  const setStartDateStr    = useWeeklyViewStore(s => s.setStartDateStr);
  const setNumWeeks        = useWeeklyViewStore(s => s.setNumWeeks);
  const setBiAnchorStr     = useWeeklyViewStore(s => s.setBiAnchorStr);
  const resetAllPlans      = useWeeklyViewStore(s => s.resetAllPlans);

  const [viewMode, setViewMode] = useState<'weekly' | 'monthly'>('weekly');
  const [selectedYear, setSelectedYear] = useState<number>(new Date().getFullYear());

  const weekRows = useMemo(() => computeWeekRows(
    bills, incomes, expenses, allocations,
    weekPlan, startingBalance, startDateStr, numWeeks, biAnchorStr,
    accountabilityEntries, markedDone, balanceOverrides, cashOverrides,
  ), [bills, incomes, expenses, allocations, weekPlan, startingBalance, startDateStr, numWeeks, biAnchorStr, accountabilityEntries, markedDone, balanceOverrides, cashOverrides]);

  // Group by month for the monthly view
  interface MonthSummary {
    monthLabel: string; income: number; planned: number; net: number; endBalance: number;
    weeks: WeekRow[];
  }
  const monthSummaries = useMemo<MonthSummary[]>(() => {
    const map = new Map<string, MonthSummary>();
    weekRows.forEach(w => {
      if (!map.has(w.monthLabel)) {
        map.set(w.monthLabel, { monthLabel: w.monthLabel, income: 0, planned: 0, net: 0, endBalance: 0, weeks: [] });
      }
      const m = map.get(w.monthLabel)!;
      m.income     += w.totalIncome;
      m.planned    += w.totalPlanned;
      m.net        += w.netThisWeek;
      m.endBalance  = w.runningBalance;
      m.weeks.push(w);
    });
    return [...map.values()];
  }, [weekRows]);

  const availableYears = useMemo(
    () => [...new Set(weekRows.map(w => w.weekStart.getFullYear()))].sort((a, b) => a - b),
    [weekRows],
  );

  const filteredMonths = useMemo(
    () => monthSummaries.filter(m => m.monthLabel.includes(String(selectedYear))),
    [monthSummaries, selectedYear],
  );

  const [expandedMonths, setExpandedMonths] = useState<Record<string, boolean>>({});
  const toggleMonth = (label: string) => setExpandedMonths(s => ({ ...s, [label]: !s[label] }));
  const scrollToMonth = (label: string) => {
    if (!expandedMonths[label]) toggleMonth(label);
    setTimeout(() => {
      document.getElementById('wv-month-' + label.toLowerCase().replace(/\s+/g, '-'))
        ?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }, 60);
  };

  if (incomes.length === 0 && bills.length === 0) {
    return (
      <Stack spacing={3}>
        <Typography variant="h5">Weekly Cash Flow Planner</Typography>
        <Alert severity="info">Add income and bills first to see your weekly cash flow.</Alert>
      </Stack>
    );
  }

  return (
    <Stack spacing={2}>
      <Typography variant="h5">Weekly Cash Flow Planner</Typography>

      {/* Controls */}
      <Paper sx={{ p: 2 }}>
        <Grid container spacing={2}>
          <Grid size={{ xs: 12, sm: 6, md: 3 }}>
            <TextField fullWidth size="small" type="number" label="Starting Balance"
              value={startingBalance}
              onChange={e => setStartingBalance(+e.target.value)} />
          </Grid>
          <Grid size={{ xs: 12, sm: 6, md: 3 }}>
            <TextField fullWidth size="small" type="date" label="Start Date" InputLabelProps={{ shrink: true }}
              value={startDateStr}
              onChange={e => setStartDateStr(e.target.value)} />
          </Grid>
          <Grid size={{ xs: 12, sm: 6, md: 3 }}>
            <TextField fullWidth size="small" type="date" label="Biweekly Pay Anchor"
              helperText="A known biweekly payday (a Wednesday)"
              InputLabelProps={{ shrink: true }}
              value={biAnchorStr}
              onChange={e => setBiAnchorStr(e.target.value)} />
          </Grid>
          <Grid size={{ xs: 12, sm: 6, md: 3 }}>
            <TextField fullWidth size="small" type="number" label="Weeks to Show"
              value={numWeeks}
              onChange={e => setNumWeeks(+e.target.value)}
              inputProps={{ min: 1 }} />
          </Grid>
        </Grid>

        <Stack direction="row" spacing={1} sx={{ mt: 2, flexWrap: 'wrap', gap: 1 }} alignItems="center">
          <ButtonGroup size="small">
            {WEEK_PRESETS.map(p => (
              <Button key={p.value}
                variant={numWeeks === p.value ? 'contained' : 'outlined'}
                onClick={() => setNumWeeks(p.value)}>{p.label}</Button>
            ))}
          </ButtonGroup>

          <ToggleButtonGroup
            value={viewMode}
            exclusive
            size="small"
            onChange={(_, v) => v && setViewMode(v)}
          >
            <ToggleButton value="weekly">Weekly</ToggleButton>
            <ToggleButton value="monthly">Monthly</ToggleButton>
          </ToggleButtonGroup>

          <Box sx={{ flex: 1 }} />
          <Button size="small" startIcon={<RestartAltIcon />} onClick={() => {
            if (confirm('Reset all payment-plan choices, locks, and paid/done flags?')) resetAllPlans();
          }}>Reset Plans</Button>
        </Stack>
      </Paper>

      {viewMode === 'weekly' ? (
        <>
          {/* Year + month jump nav */}
          {availableYears.length > 0 && (
            <Paper sx={{ p: 1.5, position: 'sticky', top: 0, zIndex: 10 }}>
              <Stack direction="row" spacing={1.5} alignItems="center" sx={{ flexWrap: 'wrap', gap: 1 }}>
                <TextField size="small" select label="Year" value={selectedYear}
                  onChange={e => setSelectedYear(+e.target.value)} sx={{ minWidth: 100 }}>
                  {availableYears.map(y => <MenuItem key={y} value={y}>{y}</MenuItem>)}
                </TextField>
                <Stack direction="row" spacing={0.5} sx={{ flexWrap: 'wrap', gap: 0.5 }}>
                  {filteredMonths.map(m => (
                    <Button key={m.monthLabel} size="small" variant="outlined"
                      onClick={() => scrollToMonth(m.monthLabel)}>
                      {m.monthLabel.slice(0, 3)}
                    </Button>
                  ))}
                </Stack>
              </Stack>
            </Paper>
          )}

          {/* Months accordion with weeks inside */}
          {filteredMonths.map(m => (
            <Paper key={m.monthLabel} sx={{ overflow: 'hidden' }} id={'wv-month-' + m.monthLabel.toLowerCase().replace(/\s+/g, '-')}>
              <Box
                sx={{ p: 1.5, cursor: 'pointer', backgroundColor: 'action.hover',
                      display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}
                onClick={() => toggleMonth(m.monthLabel)}
              >
                <Stack direction="row" spacing={1.5} alignItems="center">
                  {expandedMonths[m.monthLabel] ? <ExpandLessIcon /> : <ExpandMoreIcon />}
                  <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{m.monthLabel}</Typography>
                  <Chip size="small" label={`${m.weeks.length}w`} />
                </Stack>
                <Stack direction="row" spacing={2} sx={{ fontSize: 13 }}>
                  <Typography variant="caption">Income: <strong style={{ color: '#2e7d32' }}>{fmtFull(m.income)}</strong></Typography>
                  <Typography variant="caption">Planned: <strong style={{ color: '#c62828' }}>{fmtFull(m.planned)}</strong></Typography>
                  <Typography variant="caption">Net: <strong style={{ color: m.net >= 0 ? '#2e7d32' : '#c62828' }}>{fmtFull(m.net)}</strong></Typography>
                  <Typography variant="caption">End: <strong style={{ color: m.endBalance >= 0 ? '#2e7d32' : '#c62828' }}>{fmtFull(m.endBalance)}</strong></Typography>
                </Stack>
              </Box>
              <Collapse in={!!expandedMonths[m.monthLabel]}>
                <Box sx={{ p: 1.5 }}>
                  {m.weeks.map(w => <WeekCard key={w.weekKey} week={w} />)}
                </Box>
              </Collapse>
            </Paper>
          ))}
        </>
      ) : (
        /* ── Monthly summary table ── */
        <TableContainer component={Paper}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Month</TableCell>
                <TableCell align="right">Income</TableCell>
                <TableCell align="right">Planned</TableCell>
                <TableCell align="right">Net</TableCell>
                <TableCell align="right">End Balance</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {monthSummaries.map(m => (
                <TableRow key={m.monthLabel} hover>
                  <TableCell sx={{ fontWeight: 500 }}>{m.monthLabel}</TableCell>
                  <TableCell align="right" sx={{ color: 'success.main' }}>{fmtFull(m.income)}</TableCell>
                  <TableCell align="right" sx={{ color: 'error.main' }}>{fmtFull(m.planned)}</TableCell>
                  <TableCell align="right" sx={{ color: m.net >= 0 ? 'success.main' : 'error.main', fontWeight: 600 }}>
                    {fmtFull(m.net)}
                  </TableCell>
                  <TableCell align="right" sx={{ color: m.endBalance >= 0 ? 'success.main' : 'error.main', fontWeight: 700 }}>
                    {fmtFull(m.endBalance)}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Stack>
  );
}
