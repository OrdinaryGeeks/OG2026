import { lazy, Suspense } from 'react';
import { NavLink, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, ThemeProvider, Toolbar,
  Typography, Tabs, Tab, CircularProgress,
} from '@mui/material';
import { casinoTheme } from './theme';

// Pages are lazy so Chart.js / the data grid only load when their tab opens.
const DashboardPage     = lazy(() => import('./pages/DashboardPage').then(m => ({ default: m.DashboardPage })));
const SessionsPage      = lazy(() => import('./pages/SessionsPage').then(m => ({ default: m.SessionsPage })));
const SessionDetailPage = lazy(() => import('./pages/SessionDetailPage').then(m => ({ default: m.SessionDetailPage })));
const TableModePage     = lazy(() => import('./pages/TableModePage').then(m => ({ default: m.TableModePage })));

// Absolute paths only — React Router 7 resolves relative `to=` against the
// current pathname, so a relative link would compound (architecture §2.2).
const TABS: { label: string; to: string }[] = [
  { label: 'Dashboard',  to: '/casino' },
  { label: 'Sessions',   to: '/casino/sessions' },
  { label: 'Table Mode', to: '/casino/table' },
];

function TabBar() {
  const loc = useLocation();
  const currentIndex = (() => {
    let best = 0; let bestLen = 0;
    TABS.forEach((t, i) => {
      const isRoot = t.to === '/casino';
      const match = isRoot
        ? loc.pathname === '/casino'
        : loc.pathname === t.to || loc.pathname.startsWith(t.to + '/');
      if (match && t.to.length >= bestLen) { best = i; bestLen = t.to.length; }
    });
    // Session detail lives under /casino/sessions — keep Sessions tab active.
    if (loc.pathname.startsWith('/casino/sessions')) {
      best = TABS.findIndex(t => t.to === '/casino/sessions');
    }
    return best;
  })();

  return (
    <Tabs value={currentIndex} variant="scrollable" scrollButtons="auto"
      sx={{ borderBottom: 1, borderColor: 'divider' }}>
      {TABS.map(t => (
        <Tab key={t.to} label={t.label} component={NavLink} to={t.to} end={t.to === '/casino'} />
      ))}
    </Tabs>
  );
}

function PageFallback() {
  return (
    <Box sx={{ display: 'flex', justifyContent: 'center', py: 8 }}>
      <CircularProgress />
    </Box>
  );
}

/**
 * Casino Spending Tracker section entry point. Mounted in App.tsx under a
 * <ProtectedRoute>. <ThemeProvider> + <CssBaseline> live HERE, not at the app
 * root, per architecture doc §2.2.
 */
export function CasinoShell() {
  return (
    <ThemeProvider theme={casinoTheme}>
      <CssBaseline />
      <Box className="og-section-frame" sx={{ minHeight: '100vh', backgroundColor: 'background.default' }}>
        <Container maxWidth="lg" disableGutters sx={{ px: { xs: 2, md: 3 } }}>
          <AppBar position="static">
            <Toolbar sx={{ gap: 1.5 }}>
              <Typography variant="h6" sx={{ fontWeight: 800 }}>
                Casino<Box component="span" sx={{ color: 'primary.main', ml: 0.5 }}>Tracker</Box>
              </Typography>
            </Toolbar>
            <TabBar />
          </AppBar>
        </Container>

        <Container maxWidth="lg" sx={{ py: 3 }}>
          <Suspense fallback={<PageFallback />}>
            <Routes>
              <Route index                element={<DashboardPage />} />
              <Route path="sessions"      element={<SessionsPage />} />
              <Route path="sessions/:id"  element={<SessionDetailPage />} />
              <Route path="table"         element={<TableModePage />} />
              <Route path="*"             element={<Navigate to="/casino" replace />} />
            </Routes>
          </Suspense>
        </Container>
      </Box>
    </ThemeProvider>
  );
}
