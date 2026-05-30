import { lazy, Suspense } from 'react';
import { NavLink, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import {
  AppBar, Box, CircularProgress, Container, CssBaseline,
  Tab, Tabs, ThemeProvider, Toolbar, Typography,
} from '@mui/material';
import { groupNoteTakeTheme } from './theme';

const HomePage         = lazy(() => import('./pages/HomePage').then((m) => ({ default: m.HomePage })));
const GroupsPage       = lazy(() => import('./pages/GroupsPage').then((m) => ({ default: m.GroupsPage })));
const NotesPage        = lazy(() => import('./pages/NotesPage').then((m) => ({ default: m.NotesPage })));
const QuestionsPage    = lazy(() => import('./pages/QuestionsPage').then((m) => ({ default: m.QuestionsPage })));
const QuizAlertsPage   = lazy(() => import('./pages/QuizAlertsPage').then((m) => ({ default: m.QuizAlertsPage })));
const AssignmentsPage  = lazy(() => import('./pages/AssignmentsPage').then((m) => ({ default: m.AssignmentsPage })));

// Absolute paths only — React Router 7 resolves relative `to=` against the
// current pathname, so any relative link would compound. ARCHITECTURE §2.2.
const TABS: { label: string; to: string }[] = [
  { label: 'Home',         to: '/groupnotetake' },
  { label: 'Notes',        to: '/groupnotetake/notes' },
  { label: 'Questions',    to: '/groupnotetake/questions' },
  { label: 'Quiz Alerts',  to: '/groupnotetake/quiz-alerts' },
  { label: 'Assignments',  to: '/groupnotetake/assignments' },
  { label: 'Groups',       to: '/groupnotetake/groups' },
];

function TabBar() {
  const loc = useLocation();
  const currentIndex = (() => {
    let best = 0; let bestLen = 0;
    TABS.forEach((t, i) => {
      const p = t.to;
      const match = loc.pathname === p
        || (p !== '/groupnotetake' && loc.pathname.startsWith(p + '/'));
      if (match && p.length > bestLen) { best = i; bestLen = p.length; }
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
      {TABS.map((t) => (
        <Tab key={t.to} label={t.label} component={NavLink} to={t.to} end={t.to === '/groupnotetake'} />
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
 * Section entry point. Mounted in `App.tsx` under a `<ProtectedRoute>`.
 * `<ThemeProvider>` + `<CssBaseline>` are mounted HERE per ARCHITECTURE §2.2.
 */
export function GroupNoteTakeShell() {
  return (
    <ThemeProvider theme={groupNoteTakeTheme}>
      <CssBaseline />
      <Box className="og-section-frame" sx={{ minHeight: '100vh', backgroundColor: 'background.default' }}>
        <Container maxWidth="xl" disableGutters sx={{ px: { xs: 2, md: 3 } }}>
          <AppBar position="static">
            <Toolbar sx={{ gap: 1.5 }}>
              <img
                src="/images/groupnotetake.png"
                alt="GroupNoteTake"
                style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
              />
              <Typography variant="h6" sx={{ fontWeight: 700 }}>GroupNoteTake</Typography>
            </Toolbar>
            <TabBar />
          </AppBar>
        </Container>

        <Container maxWidth="xl" sx={{ py: 3 }}>
          <Suspense fallback={<PageFallback />}>
            <Routes>
              <Route index               element={<HomePage />} />
              <Route path="notes"        element={<NotesPage />} />
              <Route path="questions"    element={<QuestionsPage />} />
              <Route path="quiz-alerts"  element={<QuizAlertsPage />} />
              <Route path="assignments"  element={<AssignmentsPage />} />
              <Route path="groups"       element={<GroupsPage />} />
              <Route path="*"            element={<Navigate to="/groupnotetake" replace />} />
            </Routes>
          </Suspense>
        </Container>
      </Box>
    </ThemeProvider>
  );
}
