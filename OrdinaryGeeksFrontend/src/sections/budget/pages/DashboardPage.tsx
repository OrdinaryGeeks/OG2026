import { useNavigate } from 'react-router-dom';
import {
  Box, Grid2 as Grid, Paper, Stack, Typography, LinearProgress, Button,
} from '@mui/material';
import { useBudgetStore,
  selectMonthlyIncome, selectMonthlyBills, selectMonthlyInterest,
  selectMonthlyPlanned, selectMonthlyUnplanned, selectMonthlySavings,
  selectSavingsRate, selectMonthsToGoal,
} from '../store/budgetStore';
import { fmt, monthsLabel } from '../lib/format';

interface StatCardProps {
  label: string;
  value: string;
  sub?: string;
  tone?: 'green' | 'red' | 'orange' | 'purple' | 'blue' | 'pos' | 'neg' | 'neutral';
}

function StatCard({ label, value, sub, tone = 'neutral' }: StatCardProps) {
  const palette: Record<string, { bg: string; fg: string; border: string }> = {
    green:   { bg: '#e8f5e9', fg: '#1b5e20', border: '#a5d6a7' },
    red:     { bg: '#ffebee', fg: '#b71c1c', border: '#ef9a9a' },
    orange:  { bg: '#fff3e0', fg: '#e65100', border: '#ffcc80' },
    purple:  { bg: '#f3e5f5', fg: '#4a148c', border: '#ce93d8' },
    blue:    { bg: '#e3f2fd', fg: '#0d47a1', border: '#90caf9' },
    pos:     { bg: '#e0f2f1', fg: '#004d40', border: '#80cbc4' },
    neg:     { bg: '#fbe9e7', fg: '#bf360c', border: '#ffab91' },
    neutral: { bg: '#ffffff', fg: '#37474f', border: '#cfd8dc' },
  };
  const c = palette[tone];

  return (
    <Paper sx={{
      p: 2.5, backgroundColor: c.bg, borderColor: c.border, height: '100%',
    }}>
      <Typography variant="caption" sx={{ color: c.fg, opacity: 0.85, fontWeight: 500, textTransform: 'uppercase', letterSpacing: 0.4 }}>
        {label}
      </Typography>
      <Typography variant="h4" sx={{ color: c.fg, fontWeight: 700, mt: 0.5 }}>
        {value}
      </Typography>
      {sub && <Typography variant="caption" sx={{ color: c.fg, opacity: 0.75 }}>{sub}</Typography>}
    </Paper>
  );
}

export function DashboardPage() {
  const nav = useNavigate();

  // Subscribe to the slices we need; reselect derived values via selectors
  // so this component re-renders only when those slices actually change.
  const income     = useBudgetStore(selectMonthlyIncome);
  const bills      = useBudgetStore(selectMonthlyBills);
  const interest   = useBudgetStore(selectMonthlyInterest);
  const planned    = useBudgetStore(selectMonthlyPlanned);
  const unplanned  = useBudgetStore(selectMonthlyUnplanned);
  const savings    = useBudgetStore(selectMonthlySavings);
  const rate       = useBudgetStore(selectSavingsRate);
  const goal       = useBudgetStore(s => s.savingsGoal);
  const monthsToGoal = useBudgetStore(selectMonthsToGoal);
  const isEmpty    = useBudgetStore(s => s.incomes.length === 0 && s.bills.length === 0);

  const barPct = (v: number) => income > 0 ? Math.max(0, Math.min(100, (v / income) * 100)) : 0;

  return (
    <Stack spacing={3}>
      <Typography variant="h5">Monthly Overview</Typography>

      <Grid container spacing={2}>
        <Grid size={{ xs: 12, sm: 6, md: 4 }}>
          <StatCard label="Monthly Income"   value={fmt(income)}    tone="green" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6, md: 4 }}>
          <StatCard label="Monthly Bills"    value={fmt(bills)}     tone="red" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6, md: 4 }}>
          <StatCard label="Interest Costs"   value={fmt(interest)}  tone="orange" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6, md: 4 }}>
          <StatCard label="Planned Expenses" value={fmt(planned)}   tone="purple" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6, md: 4 }}>
          <StatCard label="Unplanned Buffer" value={fmt(unplanned)} tone="blue" />
        </Grid>
        <Grid size={{ xs: 12, sm: 6, md: 4 }}>
          <StatCard
            label="Monthly Savings"
            value={fmt(savings)}
            sub={income > 0 ? `${rate.toFixed(1)}% of income` : undefined}
            tone={savings >= 0 ? 'pos' : 'neg'}
          />
        </Grid>
      </Grid>

      {/* Breakdown bar */}
      {income > 0 && (
        <Paper sx={{ p: 2.5 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>Income Breakdown</Typography>
          <Box sx={{ display: 'flex', height: 18, borderRadius: 1, overflow: 'hidden', border: '1px solid', borderColor: 'divider' }}>
            <Box sx={{ width: `${barPct(bills)}%`,     backgroundColor: '#ef5350' }} />
            <Box sx={{ width: `${barPct(planned)}%`,   backgroundColor: '#ab47bc' }} />
            <Box sx={{ width: `${barPct(unplanned)}%`, backgroundColor: '#42a5f5' }} />
            <Box sx={{ width: `${barPct(Math.max(0, savings))}%`, backgroundColor: '#66bb6a' }} />
          </Box>
          <Stack direction="row" spacing={2} sx={{ mt: 1.5, flexWrap: 'wrap' }}>
            {[
              { c: '#ef5350', l: 'Bills' },
              { c: '#ab47bc', l: 'Planned' },
              { c: '#42a5f5', l: 'Unplanned' },
              { c: '#66bb6a', l: 'Savings' },
            ].map(x => (
              <Stack key={x.l} direction="row" alignItems="center" spacing={0.5}>
                <Box sx={{ width: 10, height: 10, backgroundColor: x.c, borderRadius: '50%' }} />
                <Typography variant="caption">{x.l}</Typography>
              </Stack>
            ))}
          </Stack>
        </Paper>
      )}

      {/* Goal banner */}
      {goal > 0 && (
        <Paper sx={{ p: 2.5, backgroundColor: '#fff8e1', borderColor: '#ffe082' }}>
          <Typography variant="subtitle2" sx={{ color: '#5d4037', fontWeight: 600 }}>
            Savings Goal: {fmt(goal)}
          </Typography>
          {monthsToGoal !== null
            ? <Typography variant="h6" sx={{ color: '#5d4037', mt: 0.5 }}>
                Reached in <strong>{monthsLabel(monthsToGoal)}</strong>
              </Typography>
            : savings <= 0 && (
              <Typography variant="body2" sx={{ color: '#bf360c', mt: 0.5 }}>
                Increase savings to reach your goal
              </Typography>
            )
          }
          {monthsToGoal !== null && goal > 0 && (
            <LinearProgress
              variant="determinate"
              value={Math.min(100, 100 / monthsToGoal)}
              sx={{ mt: 1.5, height: 6, borderRadius: 1 }}
            />
          )}
        </Paper>
      )}

      {/* Empty state */}
      {isEmpty && (
        <Paper sx={{ p: 4, textAlign: 'center' }}>
          <Typography variant="body1" color="text.secondary" gutterBottom>
            Get started by adding your income and bills.
          </Typography>
          <Stack direction="row" spacing={2} justifyContent="center" sx={{ mt: 1 }}>
            <Button variant="contained" onClick={() => nav('/budget/income')}>Add Income</Button>
            <Button variant="outlined"  onClick={() => nav('/budget/bills')}>Add Bills</Button>
          </Stack>
        </Paper>
      )}
    </Stack>
  );
}
