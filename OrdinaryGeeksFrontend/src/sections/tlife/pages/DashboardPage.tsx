import {
  Box, Card, CardContent, CircularProgress, Grid2 as Grid, Stack,
  Typography,
} from '@mui/material';
import {
  MenuBook, RestaurantMenu, FitnessCenter, Public,
} from '@mui/icons-material';
import { ReactNode, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api } from '../api/client';
import { useAuth } from '../contexts/AuthContext';

interface Counts {
  myFoods: number;
  globalFoods: number;
  workouts: number;
  meals: number;
  loading: boolean;
}

export function DashboardPage() {
  const nav = useNavigate();
  const { auth } = useAuth();
  const [counts, setCounts] = useState<Counts>({
    myFoods: 0, globalFoods: 0, workouts: 0, meals: 0, loading: true,
  });

  useEffect(() => {
    let alive = true;
    (async () => {
      try {
        const [foods, globals, sessions, meals] = await Promise.all([
          api.listMyFoods('', 1, 1),
          api.listGlobalFoods('', 1, 1),
          api.listSessions(),
          api.listMeals(),
        ]);
        if (!alive) return;
        setCounts({
          myFoods: foods.total,
          globalFoods: globals.total,
          workouts: sessions.length,
          meals: meals.length,
          loading: false,
        });
      } catch {
        if (alive) setCounts((c) => ({ ...c, loading: false }));
      }
    })();
    return () => { alive = false; };
  }, []);

  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="h4" fontWeight={700}>
          Welcome back{auth?.displayName ? `, ${auth.displayName}` : ''}
        </Typography>
        <Typography color="text.secondary">
          Manage your nutrition, workouts, and backups.
        </Typography>
      </Box>

      <Grid container spacing={2}>
        <StatCard
          loading={counts.loading}
          icon={<MenuBook />}
          label="My Foods"
          value={counts.myFoods}
          onClick={() => nav('/foods')}
        />
        <StatCard
          loading={counts.loading}
          icon={<Public />}
          label="Global Foods"
          value={counts.globalFoods}
          onClick={() => nav('/global-foods')}
        />
        <StatCard
          loading={counts.loading}
          icon={<RestaurantMenu />}
          label="Logged Meals"
          value={counts.meals}
          onClick={() => nav('/meals')}
        />
        <StatCard
          loading={counts.loading}
          icon={<FitnessCenter />}
          label="Workout Sessions"
          value={counts.workouts}
          onClick={() => nav('/workouts')}
        />
      </Grid>
    </Stack>
  );
}

function StatCard({
  icon, label, value, loading, onClick,
}: {
  icon: ReactNode; label: string; value: number;
  loading: boolean; onClick?: () => void;
}) {
  return (
    <Grid size={{ xs: 12, sm: 6, md: 3 }}>
      <Card
        sx={{
          cursor: onClick ? 'pointer' : 'default',
          '&:hover': { boxShadow: onClick ? 6 : undefined },
        }}
        onClick={onClick}
      >
        <CardContent>
          <Stack direction="row" alignItems="center" spacing={2}>
            <Box color="primary.main" sx={{ '& svg': { fontSize: 36 } }}>
              {icon}
            </Box>
            <Box flexGrow={1}>
              <Typography variant="caption" color="text.secondary">
                {label}
              </Typography>
              <Typography variant="h4" fontWeight={700}>
                {loading ? <CircularProgress size={20} /> : value}
              </Typography>
            </Box>
          </Stack>
        </CardContent>
      </Card>
    </Grid>
  );
}
