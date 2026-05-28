import { useEffect, useMemo, useState } from 'react';
import {
  Box, Button, Checkbox, Chip, FormControlLabel, Grid2 as Grid, IconButton, MenuItem,
  Paper, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField,
  ToggleButton, ToggleButtonGroup, Typography, Alert, Tooltip,
} from '@mui/material';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckIcon from '@mui/icons-material/Check';
import CloseIcon from '@mui/icons-material/Close';
import AddIcon from '@mui/icons-material/Add';
import {
  Chart as ChartJS, CategoryScale, LinearScale, PointElement, LineElement,
  Title, Tooltip as ChartTooltip, Legend, Filler,
  type ChartData, type ChartOptions,
} from 'chart.js';
import { Line } from 'react-chartjs-2';
import {
  amortizeSingle, amortizeMin, amortizeStrategy,
  interestFromBalances, payoffMonth, dateToAmortMonth,
  type DebtInput, type OneTimeAlloc,
} from '../lib/amortize';
import type { Bill, Allocation } from '../types/models';
import {
  useBudgetStore, selectMonthlySavings,
} from '../store/budgetStore';
import { fmt, fmtFull, monthsLabel } from '../lib/format';

// Register Chart.js components once at module load.
ChartJS.register(
  CategoryScale, LinearScale, PointElement, LineElement,
  Title, ChartTooltip, Legend, Filler,
);

// ── Palette (matches Angular original) ─────────────────────────────────────
const PALETTE = [
  '#3b82f6', '#ef4444', '#22c55e', '#f97316',
  '#a855f7', '#14b8a6', '#f59e0b', '#6366f1',
  '#ec4899', '#84cc16',
];

function hexFade(hex: string, alpha: number): string {
  const r = parseInt(hex.slice(1, 3), 16);
  const g = parseInt(hex.slice(3, 5), 16);
  const b = parseInt(hex.slice(5, 7), 16);
  return `rgba(${r},${g},${b},${alpha})`;
}

function pad(arr: number[], len: number): number[] {
  const r = [...arr];
  while (r.length < len) r.push(0);
  return r;
}

function todayISO(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

// ── Min-override store (small, kept inline) ─────────────────────────────────
const K_MIN_OVERRIDES = 'btm_min_overrides';
function loadMinOverrides(): Record<string, number> {
  try { return JSON.parse(localStorage.getItem(K_MIN_OVERRIDES) || '{}'); }
  catch { return {}; }
}
function saveMinOverrides(v: Record<string, number>) {
  try { localStorage.setItem(K_MIN_OVERRIDES, JSON.stringify(v)); } catch {}
}

interface DebtStats {
  id: string;
  name: string;
  balance: number;
  apr: number;
  payment: number;
  payoffMonths: number | null;
  minPayoffMonths: number | null;
  totalInterest: number;
  minTotalInterest: number;
  interestSaved: number;
  isUnpayable: boolean;
  basePayoffMonths: number | null;
  baseTotalInterest: number;
  allocTimeSaved: number;
  allocInterestSaved: number;
  hasAllocs: boolean;
}

export function DebtPage() {
  const bills          = useBudgetStore(s => s.bills);
  const allocations    = useBudgetStore(s => s.allocations);
  const addAlloc       = useBudgetStore(s => s.addAllocation);
  const updateAlloc    = useBudgetStore(s => s.updateAllocation);
  const removeAlloc    = useBudgetStore(s => s.removeAllocation);
  const monthlySavings = useBudgetStore(selectMonthlySavings);

  const debts = useMemo<Bill[]>(
    () => bills.filter(b => b.balance > 0 && b.interestRate > 0),
    [bills],
  );
  const debtInputs = useMemo<DebtInput[]>(
    () => debts.map(d => ({ id: d.id, balance: d.balance, apr: d.interestRate, payment: d.amount })),
    [debts],
  );

  // ── UI state ──
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());
  const [strategyMode, setStrategyMode] = useState<'none' | 'avalanche' | 'snowball'>('avalanche');
  const [showMin, setShowMin] = useState(true);
  const [showStrategy, setShowStrategy] = useState(true);
  const [extraPool, setExtraPool] = useState<number>(0);
  const [minOverrides, setMinOverrides] = useState<Record<string, number>>(() => loadMinOverrides());

  // Add allocation form
  const [newAlloc, setNewAlloc] = useState<Partial<Allocation>>({
    debtId: '', date: todayISO(), amount: 0, label: '',
  });

  // Edit allocation
  const [editingAllocId, setEditingAllocId] = useState<string | null>(null);
  const [editAlloc, setEditAlloc] = useState<Partial<Allocation>>({});

  // Edit min override
  const [editingMinId, setEditingMinId] = useState<string | null>(null);
  const [editingMinVal, setEditingMinVal] = useState<number>(0);

  // ── Effects: keep selection in sync with debt list; default extra pool ──
  useEffect(() => {
    setSelectedIds(prev => {
      if (prev.size === 0) return new Set(debts.map(d => d.id)); // first load: select all
      const next = new Set<string>();
      const ids = new Set(debts.map(d => d.id));
      prev.forEach(id => { if (ids.has(id)) next.add(id); });
      // Add any new debts not previously selected
      ids.forEach(id => { if (!prev.has(id)) next.add(id); });
      return next;
    });
  }, [debts]);

  useEffect(() => {
    if (monthlySavings > 0 && extraPool === 0) setExtraPool(Math.round(monthlySavings));
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [monthlySavings]);

  useEffect(() => { saveMinOverrides(minOverrides); }, [minOverrides]);

  // ── Amortization schedules (recomputed on dependency change) ──
  const schedules = useMemo(() => {
    const allocsByDebt = allocations.map(a => ({
      debtId: a.debtId, month: dateToAmortMonth(a.date), amount: a.amount,
    } as OneTimeAlloc));

    const curr  = new Map<string, number[]>();
    const base  = new Map<string, number[]>();
    const min   = new Map<string, number[]>();
    debtInputs.forEach(d => {
      curr.set(d.id, amortizeSingle(d.balance, d.apr, d.payment, allocsByDebt.filter(a => a.debtId === d.id)));
      base.set(d.id, amortizeSingle(d.balance, d.apr, d.payment, []));
      const minPmt = minOverrides[d.id] ?? null;
      min.set(d.id, amortizeMin(d.balance, d.apr, minPmt));
    });

    const strategy = strategyMode === 'none'
      ? new Map<string, number[]>()
      : amortizeStrategy(debtInputs, strategyMode, extraPool, allocsByDebt);

    return { curr, base, min, strategy };
  }, [debtInputs, allocations, minOverrides, strategyMode, extraPool]);

  // ── Stats per debt ──
  const debtStats = useMemo<DebtStats[]>(() =>
    debtInputs.map(d => {
      const curr = schedules.curr.get(d.id) ?? [d.balance];
      const base = schedules.base.get(d.id) ?? [d.balance];
      const minB = schedules.min.get(d.id) ?? [d.balance];
      const rate = d.apr / 100 / 12;
      const isUnpayable = d.payment <= d.balance * rate;
      const totalInterest     = interestFromBalances(curr, d.apr);
      const baseTotalInterest = interestFromBalances(base, d.apr);
      const minTotalInterest  = interestFromBalances(minB, d.apr);
      const pm     = payoffMonth(curr);
      const pmBase = payoffMonth(base);
      const pmMin  = payoffMonth(minB);
      const hasAllocs = allocations.some(a => a.debtId === d.id);
      const bill = bills.find(b => b.id === d.id)!;
      return {
        id: d.id, name: bill.name,
        balance: d.balance, apr: d.apr, payment: d.payment,
        payoffMonths: pm, minPayoffMonths: pmMin,
        totalInterest, minTotalInterest,
        interestSaved: minTotalInterest - totalInterest,
        isUnpayable,
        basePayoffMonths: pmBase, baseTotalInterest,
        allocTimeSaved: Math.max(0, (pmBase ?? 0) - (pm ?? 0)),
        allocInterestSaved: Math.max(0, baseTotalInterest - totalInterest),
        hasAllocs,
      };
    }), [debtInputs, schedules, allocations, bills],
  );

  // ── Totals ──
  const totalInterest      = debtStats.reduce((s, d) => s + d.totalInterest, 0);
  const totalMinInterest   = debtStats.reduce((s, d) => s + d.minTotalInterest, 0);

  // ── Strategy summary ──
  const strategyOrder = useMemo<Bill[]>(() => {
    if (strategyMode === 'none') return [];
    const d = [...debts];
    if (strategyMode === 'avalanche') return d.sort((a, b) => b.interestRate - a.interestRate);
    return d.sort((a, b) => a.balance - b.balance);
  }, [debts, strategyMode]);

  const strategyTotalInterest = useMemo(() => {
    if (schedules.strategy.size === 0) return totalInterest;
    return debtInputs.reduce((s, d) => {
      const arr = schedules.strategy.get(d.id) ?? [d.balance];
      return s + interestFromBalances(arr, d.apr);
    }, 0);
  }, [debtInputs, schedules.strategy, totalInterest]);

  const strategyInterestSaved = totalMinInterest - strategyTotalInterest;

  const currentPayoffMonth = useMemo<number | null>(() => {
    const months = [...schedules.curr.values()].map(arr => payoffMonth(arr));
    if (months.some(m => m === null)) return null;
    return Math.max(...(months as number[]));
  }, [schedules.curr]);

  const strategyPayoffMonth = useMemo<number | null>(() => {
    if (schedules.strategy.size === 0) return null;
    const months = [...schedules.strategy.values()].map(arr => payoffMonth(arr));
    if (months.some(m => m === null)) return null;
    return Math.max(...(months as number[]));
  }, [schedules.strategy]);

  const strategyTimeSaved = currentPayoffMonth !== null && strategyPayoffMonth !== null
    ? Math.max(0, currentPayoffMonth - strategyPayoffMonth) : 0;

  // ── Chart data ──
  const chartData = useMemo<ChartData<'line'>>(() => {
    const selected = debtInputs.filter(d => selectedIds.has(d.id));
    if (selected.length === 0) return { labels: [], datasets: [] };

    const allArrs: number[][] = [];
    selected.forEach(d => {
      allArrs.push(schedules.curr.get(d.id) ?? []);
      if (showMin)                    allArrs.push(schedules.min.get(d.id) ?? []);
      if (schedules.strategy.size > 0) allArrs.push(schedules.strategy.get(d.id) ?? []);
    });
    const maxLen = Math.max(...allArrs.map(a => a.length), 2);
    const labels = Array.from({ length: maxLen }, (_, i) => `Mo ${i}`);
    const datasets: ChartData<'line'>['datasets'] = [];

    selected.forEach((d, idx) => {
      const color = PALETTE[idx % PALETTE.length];
      const colorFade = hexFade(color, 0.35);
      const bill = bills.find(b => b.id === d.id)!;
      const curr = pad(schedules.curr.get(d.id) ?? [d.balance], maxLen);

      datasets.push({
        label: bill.name, data: curr,
        borderColor: color, backgroundColor: hexFade(color, 0.08),
        borderWidth: 2.5, pointRadius: 0, pointHoverRadius: 4, tension: 0.3, fill: false,
      });

      if (allocations.some(a => a.debtId === d.id)) {
        const baseArr = pad(schedules.base.get(d.id) ?? [d.balance], maxLen);
        datasets.push({
          label: `${bill.name} (no extras)`, data: baseArr,
          borderColor: hexFade(color, 0.45), borderWidth: 1.5, borderDash: [4, 3],
          pointRadius: 0, tension: 0.3, fill: false,
        });
      }

      if (showMin) {
        const minArr = pad(schedules.min.get(d.id) ?? [d.balance], maxLen);
        datasets.push({
          label: `${bill.name} (min pmt)`, data: minArr,
          borderColor: colorFade, borderWidth: 1.5, borderDash: [5, 4],
          pointRadius: 0, tension: 0.3, fill: false,
        });
      }

      if (showStrategy && schedules.strategy.size > 0) {
        const strArr = pad(schedules.strategy.get(d.id) ?? [d.balance], maxLen);
        datasets.push({
          label: `${bill.name} (${strategyMode})`, data: strArr,
          borderColor: color, borderWidth: 2, borderDash: [3, 2],
          pointRadius: 0, tension: 0.3, fill: false,
        });
      }
    });
    return { labels, datasets };
  }, [debtInputs, selectedIds, schedules, allocations, bills, showMin, showStrategy, strategyMode]);

  const chartOptions = useMemo<ChartOptions<'line'>>(() => ({
    responsive: true,
    maintainAspectRatio: false,
    interaction: { mode: 'index' as const, intersect: false },
    plugins: {
      legend: { position: 'bottom', labels: { boxWidth: 12, font: { size: 11 } } },
      tooltip: { callbacks: { label: (ctx) => `${ctx.dataset.label}: ${fmtFull(ctx.parsed.y ?? 0)}` } },
    },
    scales: {
      x: { title: { display: true, text: 'Months from now' } },
      y: { title: { display: true, text: 'Remaining balance' },
           ticks: { callback: (v) => fmt(Number(v)) } },
    },
  }), []);

  // ── Handlers ──
  const toggleSelect = (id: string) => setSelectedIds(prev => {
    const next = new Set(prev);
    if (next.has(id)) next.delete(id); else next.add(id);
    return next;
  });

  const submitAlloc = () => {
    if (!newAlloc.debtId || !newAlloc.amount || +newAlloc.amount <= 0 || !newAlloc.date) return;
    addAlloc({
      debtId: newAlloc.debtId,
      date:   newAlloc.date,
      amount: +newAlloc.amount,
      label:  newAlloc.label ?? '',
    });
    setNewAlloc({ debtId: '', date: todayISO(), amount: 0, label: '' });
  };

  const startEditAlloc = (a: Allocation) => {
    setEditingAllocId(a.id);
    setEditAlloc({ ...a });
  };
  const saveEditAlloc = () => {
    if (!editingAllocId || !editAlloc.debtId || !editAlloc.date) return;
    updateAlloc(editingAllocId, {
      debtId: editAlloc.debtId,
      date:   editAlloc.date,
      amount: +(editAlloc.amount ?? 0),
      label:  editAlloc.label ?? '',
    });
    setEditingAllocId(null);
  };

  const setMin = (id: string) => {
    setMinOverrides(m => ({ ...m, [id]: +editingMinVal }));
    setEditingMinId(null);
  };
  const clearMin = (id: string) => {
    setMinOverrides(m => { const n = { ...m }; delete n[id]; return n; });
    setEditingMinId(null);
  };

  if (debts.length === 0) {
    return (
      <Stack spacing={3}>
        <Typography variant="h5">Debt Payoff Planner</Typography>
        <Alert severity="info">
          Add bills with a balance and APR (in the Bills tab) to plan your debt payoff strategy.
        </Alert>
      </Stack>
    );
  }

  return (
    <Stack spacing={3}>
      <Typography variant="h5">Debt Payoff Planner</Typography>

      {/* Strategy + chart controls */}
      <Paper sx={{ p: 2 }}>
        <Grid container spacing={2} alignItems="center">
          <Grid size={{ xs: 12, md: 'auto' }}>
            <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>Strategy</Typography>
            <ToggleButtonGroup value={strategyMode} exclusive size="small"
              onChange={(_, v) => v && setStrategyMode(v)}>
              <ToggleButton value="none">Current</ToggleButton>
              <ToggleButton value="avalanche">Avalanche</ToggleButton>
              <ToggleButton value="snowball">Snowball</ToggleButton>
            </ToggleButtonGroup>
          </Grid>
          <Grid size={{ xs: 12, sm: 6, md: 3 }}>
            <TextField fullWidth size="small" type="number"
              label="Extra Pool (per month)"
              helperText={monthlySavings > 0 ? `Hint: ${fmt(monthlySavings)} based on savings` : undefined}
              value={extraPool}
              onChange={e => setExtraPool(+e.target.value)} />
          </Grid>
          <Grid size={{ xs: 12, md: 'auto' }}>
            <Stack direction="row" spacing={2}>
              <FormControlLabel
                control={<Checkbox size="small" checked={showMin} onChange={e => setShowMin(e.target.checked)} />}
                label="Show min-payment"
              />
              <FormControlLabel
                control={<Checkbox size="small" checked={showStrategy} onChange={e => setShowStrategy(e.target.checked)} />}
                label="Show strategy line"
              />
            </Stack>
          </Grid>
        </Grid>
      </Paper>

      {/* Debt selector */}
      <Paper sx={{ p: 2 }}>
        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1 }}>
          Click to toggle debts on the chart:
        </Typography>
        <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', gap: 1 }}>
          {debts.map((d, idx) => (
            <Chip
              key={d.id} label={d.name}
              size="small"
              onClick={() => toggleSelect(d.id)}
              variant={selectedIds.has(d.id) ? 'filled' : 'outlined'}
              sx={{
                backgroundColor: selectedIds.has(d.id) ? PALETTE[idx % PALETTE.length] : 'transparent',
                color:            selectedIds.has(d.id) ? '#fff' : 'text.primary',
                borderColor:      PALETTE[idx % PALETTE.length],
              }}
            />
          ))}
        </Stack>
      </Paper>

      {/* Chart */}
      <Paper sx={{ p: 2, height: 460 }}>
        {chartData.datasets.length === 0
          ? <Typography color="text.secondary" sx={{ textAlign: 'center', mt: 8 }}>
              Select at least one debt to chart.
            </Typography>
          : <Line data={chartData} options={chartOptions} />
        }
      </Paper>

      {/* Strategy summary */}
      {strategyMode !== 'none' && strategyOrder.length > 0 && (
        <Paper sx={{ p: 2, backgroundColor: '#e3f2fd' }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
            {strategyMode === 'avalanche'
              ? 'Avalanche — highest APR first (minimizes interest)'
              : 'Snowball — smallest balance first (fastest wins)'}
          </Typography>
          <Box component="ol" sx={{ pl: 3, my: 1 }}>
            {strategyOrder.map(d => (
              <li key={d.id}>
                <Typography variant="body2">
                  <strong>{d.name}</strong> — {d.interestRate}% APR, {fmt(d.balance)}
                </Typography>
              </li>
            ))}
          </Box>
          <Stack direction="row" spacing={3} sx={{ mt: 1.5, flexWrap: 'wrap', gap: 1 }}>
            <Typography variant="body2">
              <strong>Interest saved vs min:</strong> {fmtFull(strategyInterestSaved)}
            </Typography>
            <Typography variant="body2">
              <strong>Strategy payoff:</strong> {monthsLabel(strategyPayoffMonth ?? 0)}
            </Typography>
            {strategyTimeSaved > 0 && (
              <Typography variant="body2">
                <strong>Time saved:</strong> {monthsLabel(strategyTimeSaved)}
              </Typography>
            )}
          </Stack>
        </Paper>
      )}

      {/* Per-debt stats */}
      <Paper>
        <Box sx={{ p: 2 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>Per-debt projection</Typography>
        </Box>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Debt</TableCell>
              <TableCell align="right">Balance</TableCell>
              <TableCell align="right">APR</TableCell>
              <TableCell align="right">Payment</TableCell>
              <TableCell align="right">Payoff (current)</TableCell>
              <TableCell align="right">Interest (current)</TableCell>
              <TableCell align="right">Min payment</TableCell>
              <TableCell align="right">Saved vs Min</TableCell>
              <TableCell />
            </TableRow>
          </TableHead>
          <TableBody>
            {debtStats.map(s => (
              <TableRow key={s.id} hover>
                <TableCell sx={{ fontWeight: 500 }}>{s.name}</TableCell>
                <TableCell align="right">{fmtFull(s.balance)}</TableCell>
                <TableCell align="right">{s.apr}%</TableCell>
                <TableCell align="right">{fmtFull(s.payment)}</TableCell>
                <TableCell align="right">
                  {s.isUnpayable
                    ? <Tooltip title="Monthly payment ≤ monthly interest; balance never reaches zero."><Chip size="small" color="error" label="Never*" /></Tooltip>
                    : monthsLabel(s.payoffMonths ?? 0)}
                  {s.hasAllocs && s.allocTimeSaved > 0 && (
                    <Typography variant="caption" sx={{ display: 'block', color: 'success.main' }}>
                      −{monthsLabel(s.allocTimeSaved)} from extras
                    </Typography>
                  )}
                </TableCell>
                <TableCell align="right">{fmtFull(s.totalInterest)}</TableCell>
                <TableCell align="right">
                  {editingMinId === s.id ? (
                    <Stack direction="row" spacing={0.5} justifyContent="flex-end" alignItems="center">
                      <TextField size="small" type="number" value={editingMinVal}
                        onChange={e => setEditingMinVal(+e.target.value)} sx={{ width: 90 }} />
                      <IconButton size="small" color="primary" onClick={() => setMin(s.id)}><CheckIcon fontSize="small" /></IconButton>
                      <IconButton size="small" onClick={() => clearMin(s.id)} title="Clear override"><CloseIcon fontSize="small" /></IconButton>
                    </Stack>
                  ) : (
                    <Stack direction="row" spacing={0.5} justifyContent="flex-end" alignItems="center">
                      <span>{fmt(minOverrides[s.id] ?? Math.max(25, s.balance * 0.02))}</span>
                      <IconButton size="small"
                        onClick={() => { setEditingMinId(s.id); setEditingMinVal(minOverrides[s.id] ?? Math.max(25, s.balance * 0.02)); }}>
                        <EditIcon fontSize="small" />
                      </IconButton>
                    </Stack>
                  )}
                </TableCell>
                <TableCell align="right" sx={{ color: 'success.main', fontWeight: 600 }}>
                  {fmtFull(s.interestSaved)}
                </TableCell>
                <TableCell />
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Paper>

      {/* Allocations editor */}
      <Paper sx={{ p: 2 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>One-time extra payments</Typography>
        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1.5 }}>
          Add extra lump payments toward any debt on any date. They show in the chart and accelerate the payoff projection.
        </Typography>

        <Stack direction={{ xs: 'column', md: 'row' }} spacing={1.5} alignItems="flex-end" sx={{ mb: 2 }}>
          <TextField size="small" select label="Debt" value={newAlloc.debtId ?? ''}
            onChange={e => setNewAlloc({ ...newAlloc, debtId: e.target.value })}
            sx={{ minWidth: 180 }}>
            <MenuItem value="">— select —</MenuItem>
            {debts.map(d => <MenuItem key={d.id} value={d.id}>{d.name}</MenuItem>)}
          </TextField>
          <TextField size="small" type="date" label="Date" InputLabelProps={{ shrink: true }}
            value={newAlloc.date ?? ''}
            onChange={e => setNewAlloc({ ...newAlloc, date: e.target.value })} />
          <TextField size="small" type="number" label="Amount"
            value={newAlloc.amount || ''}
            onChange={e => setNewAlloc({ ...newAlloc, amount: +e.target.value })}
            sx={{ width: 130 }} />
          <TextField size="small" label="Label (optional)"
            value={newAlloc.label ?? ''}
            onChange={e => setNewAlloc({ ...newAlloc, label: e.target.value })}
            sx={{ flex: 1, minWidth: 180 }} />
          <Button variant="contained" startIcon={<AddIcon />} onClick={submitAlloc}>Add</Button>
        </Stack>

        {allocations.length === 0 ? (
          <Typography color="text.secondary" variant="body2">No extra payments scheduled.</Typography>
        ) : (
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Debt</TableCell>
                <TableCell>Date</TableCell>
                <TableCell align="right">Amount</TableCell>
                <TableCell>Label</TableCell>
                <TableCell align="right" sx={{ width: 110 }}>Actions</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {[...allocations].sort((a, b) => a.date.localeCompare(b.date)).map(a => {
                const bill = bills.find(b => b.id === a.debtId);
                return editingAllocId === a.id ? (
                  <TableRow key={a.id} sx={{ backgroundColor: 'action.hover' }}>
                    <TableCell>
                      <TextField size="small" select value={editAlloc.debtId ?? ''}
                        onChange={e => setEditAlloc({ ...editAlloc, debtId: e.target.value })}
                        sx={{ minWidth: 130 }}>
                        {debts.map(d => <MenuItem key={d.id} value={d.id}>{d.name}</MenuItem>)}
                      </TextField>
                    </TableCell>
                    <TableCell>
                      <TextField size="small" type="date" value={editAlloc.date ?? ''}
                        onChange={e => setEditAlloc({ ...editAlloc, date: e.target.value })} />
                    </TableCell>
                    <TableCell align="right">
                      <TextField size="small" type="number" value={editAlloc.amount ?? 0}
                        onChange={e => setEditAlloc({ ...editAlloc, amount: +e.target.value })}
                        sx={{ width: 100 }} />
                    </TableCell>
                    <TableCell>
                      <TextField size="small" value={editAlloc.label ?? ''}
                        onChange={e => setEditAlloc({ ...editAlloc, label: e.target.value })} />
                    </TableCell>
                    <TableCell align="right">
                      <IconButton size="small" color="primary" onClick={saveEditAlloc}><CheckIcon fontSize="small" /></IconButton>
                      <IconButton size="small" onClick={() => setEditingAllocId(null)}><CloseIcon fontSize="small" /></IconButton>
                    </TableCell>
                  </TableRow>
                ) : (
                  <TableRow key={a.id} hover>
                    <TableCell>{bill?.name ?? '—'}</TableCell>
                    <TableCell>{a.date}</TableCell>
                    <TableCell align="right">{fmtFull(a.amount)}</TableCell>
                    <TableCell sx={{ color: 'text.secondary' }}>{a.label || '—'}</TableCell>
                    <TableCell align="right">
                      <IconButton size="small" onClick={() => startEditAlloc(a)}><EditIcon fontSize="small" /></IconButton>
                      <IconButton size="small" color="error" onClick={() => removeAlloc(a.id)}><DeleteIcon fontSize="small" /></IconButton>
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        )}
      </Paper>
    </Stack>
  );
}
