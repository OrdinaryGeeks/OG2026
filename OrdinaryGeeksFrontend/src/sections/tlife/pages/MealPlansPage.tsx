import {
  Alert, Box, Card, CardActionArea, CardContent, Chip,
  CircularProgress, Grid2 as Grid, MenuItem, Stack, TextField,
  Typography,
} from '@mui/material';
import {
  FitnessCenter, RestaurantMenu, LocalDining, MonitorWeight, Spa,
  TrendingDown,
} from '@mui/icons-material';
import { ReactNode, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, errorMessage } from '../api/client';
import type { MealPlanGoal, MealPlanSummaryDto } from '../types';

const GOAL_LABEL: Record<string, { label: string; icon: ReactNode; tint: string }> = {
  bulk:      { label: 'Add Muscle / Bulk',   icon: <FitnessCenter />,  tint: '#1976d2' },
  cut:       { label: 'Cut Fat / Lean',      icon: <TrendingDown />,   tint: '#d32f2f' },
  maintain:  { label: 'Maintain',            icon: <RestaurantMenu />, tint: '#7b1fa2' },
  healthy:   { label: 'Healthy Eating',      icon: <Spa />,            tint: '#388e3c' },
  lose_slow: { label: 'Lose Slowly (~½ lb)', icon: <MonitorWeight />,  tint: '#f57c00' },
  lose_fast: { label: 'Lose Faster (~1½ lb)',icon: <MonitorWeight />,  tint: '#c62828' },
};

export function MealPlansPage() {
  const nav = useNavigate();
  const [plans, setPlans] = useState<MealPlanSummaryDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [goalFilter, setGoalFilter] = useState<MealPlanGoal | ''>('');
  const [search, setSearch] = useState('');

  useEffect(() => {
    let alive = true;
    setLoading(true); setError(null);
    api.listMealPlans(goalFilter || undefined)
      .then(rows => { if (alive) setPlans(rows); })
      .catch(e => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, [goalFilter]);

  const filtered = useMemo(() => {
    const q = search.toLowerCase().trim();
    if (!q) return plans;
    return plans.filter(p =>
      p.name.toLowerCase().includes(q) ||
      p.description.toLowerCase().includes(q));
  }, [plans, search]);

  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="h4" fontWeight={700}>Meal Plans</Typography>
        <Typography color="text.secondary">
          Pick a plan that matches your goal. You can preview every day,
          see the caloric breakdown for each item, and generate a grocery
          list with one click.
        </Typography>
      </Box>

      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
        <TextField
          select
          label="Goal"
          value={goalFilter}
          onChange={(e) => setGoalFilter(e.target.value as MealPlanGoal)}
          sx={{ minWidth: 220 }}
          size="small"
        >
          <MenuItem value="">All goals</MenuItem>
          {Object.entries(GOAL_LABEL).map(([k, v]) =>
            <MenuItem key={k} value={k}>{v.label}</MenuItem>)}
        </TextField>
        <TextField
          label="Search"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          size="small"
          sx={{ flexGrow: 1, maxWidth: 360 }}
        />
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}

      {loading ? (
        <Box display="flex" justifyContent="center" py={6}>
          <CircularProgress />
        </Box>
      ) : (
        <Grid container spacing={2}>
          {filtered.map(p => (
            <Grid key={p.id} size={{ xs: 12, sm: 6, md: 4 }}>
              <PlanCard plan={p}
                onClick={() => nav(`/meal-plans/${p.id}`)} />
            </Grid>
          ))}
          {filtered.length === 0 && (
            <Grid size={{ xs: 12 }}>
              <Alert severity="info">
                No meal plans match. Try another goal or clear the search.
              </Alert>
            </Grid>
          )}
        </Grid>
      )}
    </Stack>
  );
}

function PlanCard({ plan, onClick }:
  { plan: MealPlanSummaryDto; onClick: () => void }) {
  const meta = GOAL_LABEL[plan.goal] ??
    { label: plan.goal, icon: <LocalDining />, tint: '#555' };
  return (
    <Card>
      <CardActionArea onClick={onClick} sx={{ height: '100%' }}>
        <CardContent>
          <Stack direction="row" spacing={1} alignItems="center" mb={1}>
            <Box color={meta.tint}>{meta.icon}</Box>
            <Chip label={meta.label} size="small"
              sx={{ bgcolor: meta.tint, color: '#fff' }} />
          </Stack>
          <Typography variant="h6" fontWeight={700}>{plan.name}</Typography>
          <Typography variant="body2" color="text.secondary" mt={1}
            sx={{ display: '-webkit-box',
              WebkitLineClamp: 3, WebkitBoxOrient: 'vertical',
              overflow: 'hidden' }}>
            {plan.description}
          </Typography>
          <Stack direction="row" spacing={1} mt={2} flexWrap="wrap"
            useFlexGap>
            <Chip size="small" label={`${plan.targetCalories} kcal / day`} />
            {plan.targetProteinG && (
              <Chip size="small" color="success"
                label={`P ${plan.targetProteinG}g`} />
            )}
            {plan.targetCarbsG && (
              <Chip size="small" color="warning"
                label={`C ${plan.targetCarbsG}g`} />
            )}
            {plan.targetFatG && (
              <Chip size="small" color="info"
                label={`F ${plan.targetFatG}g`} />
            )}
            <Chip size="small" label={`${plan.durationDays} days`} />
          </Stack>
        </CardContent>
      </CardActionArea>
    </Card>
  );
}
