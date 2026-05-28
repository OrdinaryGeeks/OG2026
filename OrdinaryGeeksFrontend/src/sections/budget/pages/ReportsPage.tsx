import { useMemo, useState, type ChangeEvent } from 'react';
import {
  Alert, Box, Button, Chip, Divider, MenuItem, Paper, Stack, Tab,
  Table, TableBody, TableCell, TableContainer, TableHead, TableRow,
  Tabs, TextField, Typography,
} from '@mui/material';
import DownloadIcon from '@mui/icons-material/Download';
import UploadIcon from '@mui/icons-material/Upload';
import PrintIcon from '@mui/icons-material/Print';
import TableViewIcon from '@mui/icons-material/TableView';
import {
  buildMonthlyRows, buildDebtPayoffRows, exportToExcel,
  type ExportStrategy, type ExportInputs,
} from '../lib/export';
import {
  useBudgetStore, selectMonthlySavings,
} from '../store/budgetStore';
import { useWeeklyViewStore } from '../store/weeklyViewStore';
import { downloadState, readStateFile, applyState } from '../lib/state-transfer';
import { fmt, fmtFull } from '../lib/format';

const K_MIN_OVERRIDES = 'btm_min_overrides';
function loadMinOverrides(): Record<string, number> {
  try { return JSON.parse(localStorage.getItem(K_MIN_OVERRIDES) || '{}'); }
  catch { return {}; }
}

const STRATEGY_OPTIONS: { value: ExportStrategy; label: string }[] = [
  { value: 'current',   label: 'Current plan' },
  { value: 'avalanche', label: 'Avalanche (highest APR first)' },
  { value: 'snowball',  label: 'Snowball (smallest balance first)' },
  { value: 'min',       label: 'Minimum payments' },
];

export function ReportsPage() {
  const incomes               = useBudgetStore(s => s.incomes);
  const bills                 = useBudgetStore(s => s.bills);
  const expenses              = useBudgetStore(s => s.expenses);
  const allocations           = useBudgetStore(s => s.allocations);
  const accountabilityEntries = useBudgetStore(s => s.accountabilityEntries);
  const balanceOverrides      = useBudgetStore(s => s.balanceOverrides);
  const cashOverrides         = useBudgetStore(s => s.cashOverrides);
  const savingsGoal           = useBudgetStore(s => s.savingsGoal);
  const monthlySavings        = useBudgetStore(selectMonthlySavings);
  const reloadBudget          = useBudgetStore(s => s.reloadFromStorage);

  const startingBalance = useWeeklyViewStore(s => s.startingBalance);
  const startDateStr    = useWeeklyViewStore(s => s.startDateStr);
  const numWeeks        = useWeeklyViewStore(s => s.numWeeks);
  const biAnchorStr     = useWeeklyViewStore(s => s.biAnchorStr);
  const weekPlan        = useWeeklyViewStore(s => s.weekPlan);
  const markedDone      = useWeeklyViewStore(s => s.markedDone);
  const reloadWeekly    = useWeeklyViewStore(s => s.reloadFromStorage);

  const [tab, setTab] = useState<'monthly' | 'debt'>('monthly');
  const [strategy, setStrategy] = useState<ExportStrategy>('avalanche');
  const [importError, setImportError] = useState('');
  const [importOk, setImportOk] = useState(false);

  // Monthly rows for preview — same shape used by the XLSX export
  const monthlyRows = useMemo(
    () => buildMonthlyRows(incomes, bills, expenses, allocations),
    [incomes, bills, expenses, allocations],
  );

  // Show only the first 60 months in the in-app preview
  const monthlyPreview = useMemo(() => monthlyRows.slice(0, 61), [monthlyRows]);

  const debtRows = useMemo(
    () => buildDebtPayoffRows(bills, monthlySavings, allocations, loadMinOverrides()),
    [bills, monthlySavings, allocations],
  );

  // Show first 60 months for debt comparison
  const debtPreview = useMemo(() => debtRows.slice(0, 61), [debtRows]);

  const doExport = () => {
    const minOverrides = loadMinOverrides();
    const inputs: ExportInputs = {
      incomes, bills, expenses, allocations, accountabilityEntries, minOverrides,
      weeklyView: {
        startingBalance, startDateStr, numWeeks, biAnchorStr,
        weekPlan, markedDone, balanceOverrides, cashOverrides,
      },
      savingsGoal,
      monthlySavings,
    };
    exportToExcel(strategy, inputs);
  };

  const onImport = async (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setImportError(''); setImportOk(false);
    try {
      const snap = await readStateFile(file);
      const exportedOn = new Date(snap.exported).toLocaleString();
      if (confirm(
        `Import backup from ${exportedOn}?\n\nThis will replace all current data.`
      )) {
        applyState(snap);
        reloadBudget();
        reloadWeekly();
        setImportOk(true);
      }
    } catch (err) {
      setImportError((err as Error).message);
    }
    e.target.value = '';
  };

  // Empty state
  if (incomes.length === 0 && bills.length === 0) {
    return (
      <Stack spacing={3}>
        <Typography variant="h5">Reports</Typography>
        <Alert severity="info">Add income and bills first to generate reports.</Alert>
        {/* JSON backup is still useful even with no data */}
        <Paper sx={{ p: 2.5 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>Backup &amp; Restore (JSON)</Typography>
          <Stack direction="row" spacing={1.5}>
            <Button variant="contained" startIcon={<DownloadIcon />} onClick={() => downloadState()}>
              Export backup
            </Button>
            <Button component="label" variant="outlined" startIcon={<UploadIcon />}>
              Import backup
              <input type="file" accept=".json,application/json" hidden onChange={onImport} />
            </Button>
          </Stack>
          {importError && <Typography color="error.main" sx={{ mt: 1.5 }}>⚠ {importError}</Typography>}
          {importOk    && <Typography color="success.main" sx={{ mt: 1.5 }}>✓ Imported.</Typography>}
        </Paper>
      </Stack>
    );
  }

  return (
    <Stack spacing={3} className="reports-page">
      <Typography variant="h5">Reports</Typography>

      {/* Export action bar */}
      <Paper sx={{ p: 2 }} className="no-print">
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems={{ xs: 'flex-start', sm: 'center' }}>
          <TextField select size="small" label="Debt payoff strategy"
            value={strategy} onChange={e => setStrategy(e.target.value as ExportStrategy)}
            sx={{ minWidth: 280 }}>
            {STRATEGY_OPTIONS.map(o => (
              <MenuItem key={o.value} value={o.value}>{o.label}</MenuItem>
            ))}
          </TextField>
          <Button variant="contained" startIcon={<TableViewIcon />} onClick={doExport}>
            Download XLSX
          </Button>
          <Button variant="outlined" startIcon={<PrintIcon />} onClick={() => window.print()}>
            Print
          </Button>
          {monthlySavings > 0 && (
            <Chip
              size="small"
              label={`Extra-payment pool: ${fmt(monthlySavings)}/mo (your monthly savings)`}
              color="info"
              variant="outlined"
            />
          )}
        </Stack>
      </Paper>

      {/* Preview tabs */}
      <Box className="no-print">
        <Tabs value={tab} onChange={(_, v) => setTab(v)}>
          <Tab label="Monthly overview" value="monthly" />
          <Tab label="Debt strategy comparison" value="debt" disabled={debtRows.length === 0} />
        </Tabs>
      </Box>

      {/* Monthly preview — visible when its tab is selected; also shown in print */}
      <Box sx={{ display: tab === 'monthly' ? 'block' : 'none' }} className="print-show">
        <MonthlyOverviewTable
          rows={monthlyPreview}
          truncated={monthlyRows.length > monthlyPreview.length}
          totalCount={monthlyRows.length}
        />
      </Box>

      {tab === 'debt' && debtRows.length > 0 && (
        <DebtStrategyTable
          rows={debtPreview}
          truncated={debtRows.length > debtPreview.length}
          totalCount={debtRows.length}
        />
      )}

      <Divider />

      {/* JSON backup */}
      <Paper sx={{ p: 2.5 }} className="no-print">
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>Backup &amp; Restore (plain JSON)</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }}>
          Export the full app state to a JSON file. For an <em>encrypted</em> backup, use Cloud Sync instead.
        </Typography>
        <Stack direction="row" spacing={1.5}>
          <Button variant="contained" startIcon={<DownloadIcon />} onClick={() => downloadState()}>
            Export full backup (.json)
          </Button>
          <Button component="label" variant="outlined" startIcon={<UploadIcon />}>
            Import backup
            <input type="file" accept=".json,application/json" hidden onChange={onImport} />
          </Button>
        </Stack>
        {importError && <Typography color="error.main" sx={{ mt: 1.5 }}>⚠ {importError}</Typography>}
        {importOk    && <Typography color="success.main" sx={{ mt: 1.5 }}>✓ Imported.</Typography>}
      </Paper>

      {/* Print stylesheet — hides controls, force-shows the monthly table */}
      <style>{`
        @media print {
          .no-print { display: none !important; }
          .print-show { display: block !important; }
          .reports-page { color: #000; }
          table { font-size: 10px; }
        }
      `}</style>
    </Stack>
  );
}

// ── Sub-components ────────────────────────────────────────────────────────

interface MonthlyOverviewProps {
  rows: ReturnType<typeof buildMonthlyRows>;
  truncated: boolean;
  totalCount: number;
}
function MonthlyOverviewTable({ rows, truncated, totalCount }: MonthlyOverviewProps) {
  return (
    <TableContainer component={Paper}>
      <Box sx={{ p: 1.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
          Monthly Overview
          {truncated && (
            <Typography component="span" variant="caption" color="text.secondary" sx={{ ml: 1 }}>
              (first 60 of {totalCount} months — full table in the XLSX)
            </Typography>
          )}
        </Typography>
      </Box>
      <Table size="small">
        <TableHead>
          <TableRow>
            <TableCell>Month</TableCell>
            <TableCell align="right">Income</TableCell>
            <TableCell align="right">Bill Payments</TableCell>
            <TableCell align="right">Planned</TableCell>
            <TableCell align="right">Unplanned</TableCell>
            <TableCell align="right">Net Savings</TableCell>
            <TableCell align="right">Cum. Savings</TableCell>
            <TableCell align="right">Total Debt</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map(r => (
            <TableRow key={r.month} hover sx={{ '& td': { fontVariantNumeric: 'tabular-nums' } }}>
              <TableCell>{r.month}</TableCell>
              <TableCell align="right" sx={{ color: 'success.main' }}>{fmtFull(r.income)}</TableCell>
              <TableCell align="right" sx={{ color: 'error.main' }}>{fmtFull(r.billPayments)}</TableCell>
              <TableCell align="right">{fmtFull(r.plannedExpenses)}</TableCell>
              <TableCell align="right">{fmtFull(r.unplannedBuffer)}</TableCell>
              <TableCell align="right" sx={{ fontWeight: 600, color: r.savings >= 0 ? 'success.main' : 'error.main' }}>
                {fmtFull(r.savings)}
              </TableCell>
              <TableCell align="right" sx={{ fontWeight: 600 }}>{fmtFull(r.cumSavings)}</TableCell>
              <TableCell align="right" sx={{ color: r.totalDebt > 0 ? 'warning.dark' : 'text.disabled' }}>
                {fmtFull(r.totalDebt)}
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}

interface DebtStrategyTableProps {
  rows: ReturnType<typeof buildDebtPayoffRows>;
  truncated: boolean;
  totalCount: number;
}
function DebtStrategyTable({ rows, truncated, totalCount }: DebtStrategyTableProps) {
  return (
    <TableContainer component={Paper}>
      <Box sx={{ p: 1.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
          Debt Strategy Comparison — total remaining balance per month
          {truncated && (
            <Typography component="span" variant="caption" color="text.secondary" sx={{ ml: 1 }}>
              (first 60 of {totalCount} months — per-debt breakdown in the XLSX)
            </Typography>
          )}
        </Typography>
        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.5 }}>
          Lower is better. Avalanche minimizes total interest; Snowball gives faster psychological wins.
        </Typography>
      </Box>
      <Table size="small">
        <TableHead>
          <TableRow>
            <TableCell>Month</TableCell>
            <TableCell align="right">Current</TableCell>
            <TableCell align="right">Min payment</TableCell>
            <TableCell align="right">Avalanche</TableCell>
            <TableCell align="right">Snowball</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map(r => (
            <TableRow key={r.month} hover sx={{ '& td': { fontVariantNumeric: 'tabular-nums' } }}>
              <TableCell>{r.month}</TableCell>
              <TableCell align="right">{fmt(r.totals.current)}</TableCell>
              <TableCell align="right" sx={{ color: 'warning.dark' }}>{fmt(r.totals.min)}</TableCell>
              <TableCell align="right" sx={{ color: 'success.main', fontWeight: 600 }}>{fmt(r.totals.avalanche)}</TableCell>
              <TableCell align="right" sx={{ color: 'info.main', fontWeight: 600 }}>{fmt(r.totals.snowball)}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}
