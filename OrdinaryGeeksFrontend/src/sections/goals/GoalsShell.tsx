import { Link, Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider,
  Toolbar, Typography,
} from '@mui/material';
import { createSectionTheme } from '@shared/theme/sectionTheme';
import { FeedPage } from './pages/FeedPage';
import { MyGoalsPage } from './pages/MyGoalsPage';
import { GoalDetailPage } from './pages/GoalDetailPage';
import { UpdateDetailPage } from './pages/UpdateDetailPage';
import { FriendsPage } from './pages/FriendsPage';

const goalsTheme = createSectionTheme({
  primary: '#a78bfa',
  secondary: '#7c3aed',
});

export function GoalsShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={goalsTheme}>
        <CssBaseline />
        <Container maxWidth="md" className="og-section-frame" sx={{ pb: 6 }}>
          <AppBar>
            <Toolbar variant="dense" sx={{ gap: 2, flexWrap: 'wrap' }}>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25, flexGrow: 1 }}>
                <img
                  src="/images/goaltracker.png"
                  alt="Goal Tracker"
                  style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
                />
                <Typography variant="h6" sx={{ fontWeight: 700 }}>Goal Tracker</Typography>
              </Box>
              <Box display="flex" gap={1.5} sx={{ flexWrap: 'wrap' }}>
                {/* Absolute paths — React Router 7 resolves relative `to` against
                    the current URL, which would compound the path on each click. */}
                <Link to="/goals/feed" style={{ color: 'inherit' }}>Feed</Link>
                <Link to="/goals/goals" style={{ color: 'inherit' }}>My Goals</Link>
                <Link to="/goals/friends" style={{ color: 'inherit' }}>Friends</Link>
              </Box>
            </Toolbar>
          </AppBar>
          <Box sx={{ pt: 3 }}>
            <Routes>
              <Route index element={<Navigate to="feed" replace />} />
              <Route path="feed" element={<FeedPage />} />
              <Route path="goals" element={<MyGoalsPage />} />
              <Route path="goals/:id" element={<GoalDetailPage />} />
              <Route path="updates/:id" element={<UpdateDetailPage />} />
              <Route path="friends" element={<FriendsPage />} />
              <Route path="*" element={<Navigate to="feed" replace />} />
            </Routes>
          </Box>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
