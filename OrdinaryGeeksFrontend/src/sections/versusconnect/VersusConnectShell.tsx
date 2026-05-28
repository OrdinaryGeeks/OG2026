import { Link, Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar,
  Box,
  Container,
  CssBaseline,
  StyledEngineProvider,
  ThemeProvider,
  Toolbar,
  Typography,
  createTheme,
} from '@mui/material';
import { NearbyEventsPage } from './pages/NearbyEventsPage';
import { HostEventPage } from './pages/HostEventPage';
import { EventDetailPage } from './pages/EventDetailPage';
import { MyEventsPage } from './pages/MyEventsPage';
import { FriendsPage } from './pages/FriendsPage';
import { VcProfilePage } from './pages/VcProfilePage';

const vcTheme = createTheme({
  palette: { primary: { main: '#5e35b1' }, secondary: { main: '#ff7043' } },
  shape: { borderRadius: 10 },
});

export function VersusConnectShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={vcTheme}>
        <CssBaseline />
        <AppBar position="static" color="default" elevation={0}>
          <Toolbar variant="dense">
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexGrow: 1 }}>
              <img
                src="/images/versusconnect.png"
                alt="Versus Connect"
                style={{ height: 32, width: 'auto', display: 'block' }}
              />
              <Typography variant="h6">Versus Connect</Typography>
            </Box>
            <Box display="flex" gap={2}>
              {/* Absolute paths: React Router 7 resolves relative `to`
                  against the current URL — relative links would compound. */}
              <Link to="/versusconnect/nearby" style={{ color: 'inherit' }}>
                Nearby
              </Link>
              <Link to="/versusconnect/host" style={{ color: 'inherit' }}>
                Host
              </Link>
              <Link to="/versusconnect/mine" style={{ color: 'inherit' }}>
                Mine
              </Link>
              <Link to="/versusconnect/friends" style={{ color: 'inherit' }}>
                Friends
              </Link>
              <Link to="/versusconnect/profile" style={{ color: 'inherit' }}>
                Profile
              </Link>
            </Box>
          </Toolbar>
        </AppBar>
        <Container sx={{ pt: 3, pb: 4 }}>
          <Routes>
            <Route index element={<Navigate to="nearby" replace />} />
            <Route path="nearby" element={<NearbyEventsPage />} />
            <Route path="host" element={<HostEventPage />} />
            <Route path="mine" element={<MyEventsPage />} />
            <Route path="friends" element={<FriendsPage />} />
            <Route path="profile" element={<VcProfilePage />} />
            <Route path="events/:id" element={<EventDetailPage />} />
            <Route path="*" element={<Navigate to="nearby" replace />} />
          </Routes>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
