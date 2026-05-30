import { Link, Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider,
  Toolbar, Typography,
} from '@mui/material';
import { createSectionTheme } from '@shared/theme/sectionTheme';
import { GroupsPage } from './pages/GroupsPage';
import { GroupDetailPage } from './pages/GroupDetailPage';
import { CheckInsPage } from './pages/CheckInsPage';

const cvTheme = createSectionTheme({
  primary: '#22c55e',
  secondary: '#a3e635',
});

export function CanvasVoicesShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={cvTheme}>
        <CssBaseline />
        <Container maxWidth="lg" className="og-section-frame" sx={{ pb: 6 }}>
          <AppBar>
            <Toolbar variant="dense" sx={{ gap: 2, flexWrap: 'wrap' }}>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25, flexGrow: 1 }}>
                <img
                  src="/images/canvasvoice.png"
                  alt="Canvas Voices"
                  style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
                />
                <Typography variant="h6" sx={{ fontWeight: 700 }}>Canvas Voices</Typography>
              </Box>
              <Box display="flex" gap={1.5} sx={{ flexWrap: 'wrap' }}>
                {/* Absolute paths: React Router 7 resolves relative `to`
                    against the current URL — relative links would compound. */}
                <Link to="/canvasvoices/groups" style={{ color: 'inherit' }}>Groups</Link>
                <Link to="/canvasvoices/me/checkins" style={{ color: 'inherit' }}>My check-ins</Link>
              </Box>
            </Toolbar>
          </AppBar>
          <Box sx={{ pt: 3 }}>
            <Routes>
              <Route index element={<Navigate to="groups" replace />} />
              <Route path="groups" element={<GroupsPage />} />
              <Route path="groups/:id" element={<GroupDetailPage />} />
              <Route path="me/checkins" element={<CheckInsPage />} />
              <Route path="*" element={<Navigate to="groups" replace />} />
            </Routes>
          </Box>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
