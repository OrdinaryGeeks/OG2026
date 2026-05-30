import { lazy, Suspense } from 'react';
import { NavLink, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, ThemeProvider, Toolbar,
  Typography, Tabs, Tab, CircularProgress,
} from '@mui/material';
import { grillCookTheme } from './theme';

// Lazy-load each page so heavy components only load when the user opens
// that tab. Same pattern Budget uses.
const HomePage      = lazy(() => import('./pages/HomePage').then(m => ({ default: m.HomePage })));
const KnowledgePage = lazy(() => import('./pages/KnowledgePage').then(m => ({ default: m.KnowledgePage })));
const CookPage      = lazy(() => import('./pages/CookPage').then(m => ({ default: m.CookPage })));
const HistoryPage   = lazy(() => import('./pages/HistoryPage').then(m => ({ default: m.HistoryPage })));

const TABS: { label: string; to: string }[] = [
  { label: 'Home',      to: '/grillcook' },
  { label: 'Knowledge', to: '/grillcook/knowledge' },
  { label: 'Cook Now',  to: '/grillcook/cook' },
  { label: 'History',   to: '/grillcook/history' },
];

function TabBar() {
  const loc = useLocation();
  // Find the longest tab path that prefixes the current pathname.
  const idx = (() => {
    let best = 0; let bestLen = 0;
    TABS.forEach((t, i) => {
      const p = t.to;
      const isExact   = loc.pathname === p;
      const isPrefix  = p !== '/grillcook' && loc.pathname.startsWith(p + '/');
      if (isExact || isPrefix) {
        if (p.length > bestLen) { best = i; bestLen = p.length; }
      } else if (loc.pathname === '/grillcook' && p === '/grillcook') {
        best = i; bestLen = p.length;
      }
    });
    return best;
  })();

  return (
    <Tabs
      value={idx}
      variant="scrollable"
      scrollButtons="auto"
      sx={{ borderBottom: 1, borderColor: 'divider' }}
    >
      {TABS.map(t => (
        <Tab key={t.to} label={t.label} component={NavLink} to={t.to} end={t.to === '/grillcook'} />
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
 * Section entry point. Mounted in App.tsx under <ProtectedRoute>.
 * <ThemeProvider> + <CssBaseline> live HERE, never at app root.
 */
export function GrillCookShell() {
  return (
    <ThemeProvider theme={grillCookTheme}>
      <CssBaseline />
      <Box className="og-section-frame" sx={{ minHeight: '100vh', backgroundColor: 'background.default' }}>
        <Container maxWidth="xl" disableGutters sx={{ px: { xs: 2, md: 3 } }}>
          <AppBar position="static">
            <Toolbar sx={{ gap: 1.5 }}>
              <img
                src="/images/grillcookoptimizer.png"
                alt="Grill-Cook Optimizer"
                style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
              />
              <Typography variant="h6" sx={{ fontWeight: 700 }}>
                Grill-Cook<Box component="span" sx={{ opacity: 0.7, ml: 0.5 }}>Optimizer</Box>
              </Typography>
            </Toolbar>
            <TabBar />
          </AppBar>
        </Container>

        <Container maxWidth="xl" sx={{ py: 3 }}>
          <Suspense fallback={<PageFallback />}>
            <Routes>
              <Route index               element={<HomePage />} />
              <Route path="knowledge"    element={<KnowledgePage />} />
              <Route path="knowledge/*"  element={<KnowledgePage />} />
              <Route path="cook"         element={<CookPage />} />
              <Route path="cook/:id"     element={<CookPage />} />
              <Route path="history"      element={<HistoryPage />} />
              <Route path="*"            element={<Navigate to="/grillcook" replace />} />
            </Routes>
          </Suspense>
        </Container>
      </Box>
    </ThemeProvider>
  );
}
