import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import {
  Box, Grid2 as Grid, Paper, Typography, Button, Alert, CircularProgress, Stack,
} from '@mui/material';
import {
  Chart as ChartJS, CategoryScale, LinearScale, BarElement, ArcElement,
  Tooltip, Legend,
} from 'chart.js';
import { Bar, Doughnut } from 'react-chartjs-2';
import { getStats } from '../api/client';
import type { StatsResponse } from '../types/models';
import { money, signedMoney, duration, netColor } from '../lib/format';

ChartJS.register(CategoryScale, LinearScale, BarElement, ArcElement, Tooltip, Legend);

function StatCard({ label, value, color }: { label: string; value: string; color?: string }) {
  return (
    <Paper sx={{ p: 2, height: '100%' }}>
      <Typography variant="caption" color="text.secondary">{label}</Typography>
      <Typography variant="h5" sx={{ color: color ?? 'text.primary', mt: 0.5 }}>{value}</Typography>
    </Paper>
  );
}

export function DashboardPage() {
  const [stats, setStats] = useState<StatsResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let alive = true;
    getStats()
      .then(s => { if (alive) setStats(s); })
      .catch(e => { if (alive) setError(e?.message ?? 'Failed to load stats'); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, []);

  if (loading) return <Box sx={{ display: 'flex', justifyContent: 'center', py: 8 }}><CircularProgress /></Box>;
  if (error) return <Alert severity="error">{error}</Alert>;
  if (!stats) return null;

  const empty = stats.sessionCount === 0;

  return (
    <Stack spacing={3}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h4">Dashboard</Typography>
        <Stack direction="row" spacing={1}>
          <Button variant="outlined" component={RouterLink} to="/casino/table">Table Mode</Button>
          <Button variant="contained" component={RouterLink} to="/casino/sessions">Start a session</Button>
        </Stack>
      </Box>

      {stats.openSessionCount > 0 && (
        <Alert severity="info" action={<Button color="inherit" size="small" component={RouterLink} to="/casino/table">Open Table Mode</Button>}>
          You have {stats.openSessionCount} open session{stats.openSessionCount > 1 ? 's' : ''} in progress.
        </Alert>
      )}

      {empty ? (
        <Paper sx={{ p: 4, textAlign: 'center' }}>
          <Typography variant="h6" gutterBottom>No sessions yet</Typography>
          <Typography color="text.secondary" sx={{ mb: 2 }}>
            Start a session to track your buy-in, wins/losses, time, and points.
          </Typography>
          <Button variant="contained" component={RouterLink} to="/casino/sessions">Start your first session</Button>
        </Paper>
      ) : (
        <>
          <Grid container spacing={2}>
            <Grid size={{ xs: 6, md: 3 }}>
              <StatCard label="Net result" value={signedMoney(stats.netResult)} color={netColor(stats.netResult)} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <StatCard label="Total brought (buy-in)" value={money(stats.totalBuyIn)} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <StatCard label="Total cashed out" value={money(stats.totalCashOut)} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <StatCard label="Sessions" value={`${stats.sessionCount}`} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <StatCard label="Time at tables" value={duration(stats.totalTimeMinutes)} />
            </Grid>
            <Grid size={{ xs: 6, md: 3 }}>
              <StatCard label="Points earned" value={`${stats.totalPoints}`} />
            </Grid>
          </Grid>

          <Grid container spacing={2}>
            <Grid size={{ xs: 12, md: 7 }}>
              <Paper sx={{ p: 2 }}>
                <Typography variant="h6" gutterBottom>Net by game</Typography>
                {stats.byGame.length === 0 ? (
                  <Typography color="text.secondary">No table events logged yet.</Typography>
                ) : (
                  <Bar
                    data={{
                      labels: stats.byGame.map(g => g.game),
                      datasets: [{
                        label: 'Net',
                        data: stats.byGame.map(g => g.net),
                        backgroundColor: stats.byGame.map(g => g.net >= 0 ? '#66bb6a' : '#ef5350'),
                      }],
                    }}
                    options={{ plugins: { legend: { display: false } }, responsive: true }}
                  />
                )}
              </Paper>
            </Grid>
            <Grid size={{ xs: 12, md: 5 }}>
              <Paper sx={{ p: 2 }}>
                <Typography variant="h6" gutterBottom>Sessions by casino</Typography>
                {stats.byCasino.length === 0 ? (
                  <Typography color="text.secondary">No sessions yet.</Typography>
                ) : (
                  <Doughnut
                    data={{
                      labels: stats.byCasino.map(c => c.casinoName),
                      datasets: [{
                        data: stats.byCasino.map(c => c.sessions),
                        backgroundColor: ['#c9a227', '#1b5e20', '#0277bd', '#8e24aa', '#ef6c00', '#00838f'],
                      }],
                    }}
                  />
                )}
              </Paper>
            </Grid>
          </Grid>
        </>
      )}
    </Stack>
  );
}
