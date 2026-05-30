import { lazy, Suspense } from 'react';
import { NavLink, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, ThemeProvider, Toolbar,
  Typography, Tabs, Tab, CircularProgress,
} from '@mui/material';
import { budgetTheme } from './theme';

// Lazy-load each page so heavy deps (Chart.js, xlsx, big tables) only load
// when the user actually opens that tab. Same code-split pattern App.tsx
// uses for the section itself.
const DashboardPage      = lazy(() => import('./pages/DashboardPage').then(m => ({ default: m.DashboardPage })));
const IncomePage         = lazy(() => import('./pages/IncomePage').then(m => ({ default: m.IncomePage })));
const BillsPage          = lazy(() => import('./pages/BillsPage').then(m => ({ default: m.BillsPage })));
const ExpensesPage       = lazy(() => import('./pages/ExpensesPage').then(m => ({ default: m.ExpensesPage })));
const GoalsPage          = lazy(() => import('./pages/GoalsPage').then(m => ({ default: m.GoalsPage })));
const DebtPage           = lazy(() => import('./pages/DebtPage').then(m => ({ default: m.DebtPage })));
const FicoPage           = lazy(() => import('./pages/FicoPage').then(m => ({ default: m.FicoPage })));
const CashFlowPage       = lazy(() => import('./pages/CashFlowPage').then(m => ({ default: m.CashFlowPage })));
const AccountabilityPage = lazy(() => import('./pages/AccountabilityPage').then(m => ({ default: m.AccountabilityPage })));
const ReportsPage        = lazy(() => import('./pages/ReportsPage').then(m => ({ default: m.ReportsPage })));
const SyncPage           = lazy(() => import('./pages/SyncPage').then(m => ({ default: m.SyncPage })));

// Absolute paths only — React Router 7 resolves relative `to=` against the
// current pathname, so any relative link would compound (`/budget/x` →
// `/budget/x/x` → …). Architecture doc §2.2 spells this out.
const TABS: { label: string; to: string }[] = [
  { label: 'Dashboard',      to: '/budget' },
  { label: 'Income',         to: '/budget/income' },
  { label: 'Bills',          to: '/budget/bills' },
  { label: 'Expenses',       to: '/budget/expenses' },
  { label: 'Goals',          to: '/budget/goals' },
  { label: 'Debt Payoff',    to: '/budget/debt' },
  { label: 'Fico',           to: '/budget/fico' },
  { label: 'Cash Flow',      to: '/budget/cashflow' },
  { label: 'Accountability', to: '/budget/accountability' },
  { label: 'Reports',        to: '/budget/reports' },
  { label: 'Cloud Sync',     to: '/budget/sync' },
];

function TabBar() {
  const loc = useLocation();
  // Match the longest tab path that prefixes the current pathname.
  const currentIndex = (() => {
    let best = 0; let bestLen = 0;
    TABS.forEach((t, i) => {
      const p = t.to === '/budget' ? '/budget' : t.to;
      if (loc.pathname === p || (p !== '/budget' && loc.pathname.startsWith(p + '/'))) {
        if (p.length > bestLen) { best = i; bestLen = p.length; }
      } else if (loc.pathname === '/budget' && p === '/budget') {
        best = i; bestLen = p.length;
      }
    });
    return best;
  })();

  return (
    <Tabs
      value={currentIndex}
      variant="scrollable"
      scrollButtons="auto"
      sx={{ borderBottom: 1, borderColor: 'divider' }}
    >
      {TABS.map(t => (
        <Tab
          key={t.to}
          label={t.label}
          component={NavLink}
          to={t.to}
          end={t.to === '/budget'}
        />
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
 * Section entry point. Mounted in `App.tsx` under a <ProtectedRoute>
 * (see Integration steps in README) — auth is the app's responsibility.
 *
 * <ThemeProvider> + <CssBaseline> are mounted HERE, never at the app root,
 * per architecture doc §2.2.
 */
export function BudgetShell() {
  return (
    <ThemeProvider theme={budgetTheme}>
      <CssBaseline />
      <Box className="og-section-frame" sx={{ minHeight: '100vh', backgroundColor: 'background.default' }}>
        <Container maxWidth="xl" disableGutters sx={{ px: { xs: 2, md: 3 } }}>
          <AppBar position="static">
            <Toolbar sx={{ gap: 1.5 }}>
              <img
                src="/images/budgettothemax.png"
                alt="Budget To The Max"
                style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
              />
              <Typography variant="h6" sx={{ fontWeight: 700 }}>
                Budget<Box component="span" sx={{ opacity: 0.7, ml: 0.5 }}>ToTheMax</Box>
              </Typography>
            </Toolbar>
            <TabBar />
          </AppBar>
        </Container>

        <Container maxWidth="xl" sx={{ py: 3 }}>
          <Suspense fallback={<PageFallback />}>
            <Routes>
              <Route index                  element={<DashboardPage />} />
              <Route path="income"          element={<IncomePage />} />
              <Route path="bills"           element={<BillsPage />} />
              <Route path="expenses"        element={<ExpensesPage />} />
              <Route path="goals"           element={<GoalsPage />} />
              <Route path="debt"            element={<DebtPage />} />
              <Route path="fico"            element={<FicoPage />} />
              <Route path="cashflow"        element={<CashFlowPage />} />
              <Route path="accountability"  element={<AccountabilityPage />} />
              <Route path="reports"         element={<ReportsPage />} />
              <Route path="sync"            element={<SyncPage />} />
              <Route path="*"               element={<Navigate to="/budget" replace />} />
            </Routes>
          </Suspense>
        </Container>
      </Box>
    </ThemeProvider>
  );
}
