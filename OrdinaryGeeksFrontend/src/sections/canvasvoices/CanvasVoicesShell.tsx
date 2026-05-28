import { Link, Navigate, Route, Routes } from 'react-router-dom';
import { AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider, Toolbar, Typography, createTheme } from '@mui/material';
import { GroupsPage } from './pages/GroupsPage';
import { GroupDetailPage } from './pages/GroupDetailPage';
import { CheckInsPage } from './pages/CheckInsPage';

const cvTheme = createTheme({
  palette: { primary: { main: '#2e7d32' }, secondary: { main: '#558b2f' } },
  shape: { borderRadius: 8 },
});

export function CanvasVoicesShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={cvTheme}>
        <CssBaseline />
        <AppBar position="static" color="default" elevation={0}>
          <Toolbar variant="dense">
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexGrow: 1 }}>
              <img
                src="/images/canvasvoice.png"
                alt="Canvas Voices"
                style={{ height: 32, width: 'auto', display: 'block' }}
              />
              <Typography variant="h6">Canvas Voices</Typography>
            </Box>
            <Box display="flex" gap={2}>
              {/* Absolute paths: React Router 7 resolves relative `to`
                  against the current URL, so clicking "Groups" from
                  /canvasvoices/groups would compound the path. */}
              <Link to="/canvasvoices/groups" style={{ color: 'inherit' }}>Groups</Link>
              <Link to="/canvasvoices/me/checkins" style={{ color: 'inherit' }}>My check-ins</Link>
            </Box>
          </Toolbar>
        </AppBar>
        <Container sx={{ pt: 3 }}>
          <Routes>
            <Route index element={<Navigate to="groups" replace />} />
            <Route path="groups" element={<GroupsPage />} />
            <Route path="groups/:id" element={<GroupDetailPage />} />
            <Route path="me/checkins" element={<CheckInsPage />} />
            <Route path="*" element={<Navigate to="groups" replace />} />
          </Routes>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
