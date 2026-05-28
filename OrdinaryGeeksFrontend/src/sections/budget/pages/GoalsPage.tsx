import { useState } from 'react';
import {
  Button, Grid2 as Grid, Paper, Stack, Table, TableBody, TableCell, TableHead, TableRow,
  TextField, Typography, Box, Alert,
} from '@mui/material';
import {
  useBudgetStore, selectMonthlySavings, selectSavingsRate, selectMonthsToGoal,
  selectMonthlyInterest,
} from '../store/budgetStore';
import { fmt, fmtFull, monthsLabel } from '../lib/format';

export function GoalsPage() {
  const monthlySavings = useBudgetStore(selectMonthlySavings);
  const savingsRate    = useBudgetStore(selectSavingsRate);
  const goal           = useBudgetStore(s => s.savingsGoal);
  const monthsToGoal   = useBudgetStore(selectMonthsToGoal);
  const monthlyInt     = useBudgetStore(selectMonthlyInterest);
  const setGoal        = useBudgetStore(s => s.setSavingsGoal);

  const [draft, setDraft] = useState<number>(goal);

  const milestoneMonths = (pct: number): string => {
    if (monthlySavings <= 0 || goal <= 0) return '—';
    return monthsLabel(Math.ceil((goal * pct / 100) / monthlySavings));
  };

  return (
    <Stack spacing={3}>
      <Typography variant="h5">Savings Goals</Typography>

      {/* Set goal */}
      <Paper sx={{ p: 2.5 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>Set a Savings Goal</Typography>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems="flex-end">
          <TextField label="Goal Amount ($)" type="number" placeholder="e.g. 10000"
            value={draft || ''} onChange={e => setDraft(+e.target.value)} sx={{ minWidth: 200 }} />
          <Button variant="contained" onClick={() => setGoal(draft)} sx={{ height: 56 }}>Save Goal</Button>
        </Stack>
      </Paper>

      {/* Summary */}
      <Grid container spacing={2}>
        <Grid size={{ xs: 12, md: 4 }}>
          <Paper sx={{ p: 2.5 }}>
            <Typography variant="caption" color="text.secondary" sx={{ textTransform: 'uppercase', letterSpacing: 0.4 }}>
              Monthly Savings
            </Typography>
            <Typography variant="h5" sx={{ fontWeight: 700, color: monthlySavings < 0 ? 'error.main' : 'success.main', mt: 0.5 }}>
              {fmtFull(monthlySavings)}
            </Typography>
          </Paper>
        </Grid>
        <Grid size={{ xs: 12, md: 4 }}>
          <Paper sx={{ p: 2.5 }}>
            <Typography variant="caption" color="text.secondary" sx={{ textTransform: 'uppercase', letterSpacing: 0.4 }}>
              Savings Rate
            </Typography>
            <Typography variant="h5" sx={{ fontWeight: 700, mt: 0.5 }}>
              {savingsRate.toFixed(1)}%
            </Typography>
          </Paper>
        </Grid>
        <Grid size={{ xs: 12, md: 4 }}>
          <Paper sx={{ p: 2.5 }}>
            <Typography variant="caption" color="text.secondary" sx={{ textTransform: 'uppercase', letterSpacing: 0.4 }}>
              Yearly Savings
            </Typography>
            <Typography variant="h5" sx={{ fontWeight: 700, color: monthlySavings < 0 ? 'error.main' : 'success.main', mt: 0.5 }}>
              {fmtFull(monthlySavings * 12)}
            </Typography>
          </Paper>
        </Grid>
      </Grid>

      {/* Goal result */}
      {goal > 0 && (
        <Paper sx={{ p: 3, backgroundColor: '#fff8e1', borderColor: '#ffe082' }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, color: '#5d4037' }}>
            Goal: {fmt(goal)}
          </Typography>
          {monthsToGoal !== null ? (
            <>
              <Typography variant="h4" sx={{ fontWeight: 700, color: '#5d4037', mt: 0.5 }}>
                {monthsLabel(monthsToGoal)}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                at {fmtFull(monthlySavings)}/month
              </Typography>

              <Box sx={{ mt: 2 }}>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <TableCell>Milestone</TableCell>
                      <TableCell>Amount</TableCell>
                      <TableCell>Time to Reach</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {[25, 50, 75, 100].map(pct => (
                      <TableRow key={pct}>
                        <TableCell>{pct}%</TableCell>
                        <TableCell>{fmt(goal * pct / 100)}</TableCell>
                        <TableCell>{milestoneMonths(pct)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </Box>
            </>
          ) : monthlySavings <= 0 ? (
            <Alert severity="warning" sx={{ mt: 1 }}>
              You're currently not saving money. Reduce expenses or increase income to reach your goal.
            </Alert>
          ) : null}
        </Paper>
      )}

      {/* Interest insight */}
      {monthlyInt > 0 && (
        <Alert severity="info">
          <strong>Interest insight:</strong> You're paying {fmtFull(monthlyInt)}/month in interest
          ({fmtFull(monthlyInt * 12)}/year). Paying down high-interest debt first will accelerate your savings.
        </Alert>
      )}
    </Stack>
  );
}
