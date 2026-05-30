import { Link, Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider,
  Toolbar, Typography,
} from '@mui/material';
import { createSectionTheme } from '@shared/theme/sectionTheme';
import { NearbyEventsPage } from './pages/NearbyEventsPage';
import { HostEventPage } from './pages/HostEventPage';
import { EventDetailPage } from './pages/EventDetailPage';
import { MyEventsPage } from './pages/MyEventsPage';
import { FriendsPage } from './pages/FriendsPage';
import { VcProfilePage } from './pages/VcProfilePage';

const vcTheme = createSectionTheme({
  primary: '#a855f7',
  secondary: '#ff7043',
});

export function VersusConnectShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={vcTheme}>
        <CssBaseline />
        <Container maxWidth="lg" className="og-section-frame" sx={{ pb: 6 }}>
          <AppBar>
            <Toolbar variant="dense" sx={{ gap: 2, flexWrap: 'wrap' }}>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25, flexGrow: 1 }}>
                <img
                  src="/images/versusconnect.png"
                  alt="Versus Connect"
                  style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
                />
                <Typography variant="h6" sx={{ fontWeight: 700 }}>Versus Connect</Typography>
              </Box>
              <Box display="flex" gap={1.5} sx={{ flexWrap: 'wrap' }}>
                {/* Absolute paths: React Router 7 resolves relative `to`
                    against the current URL — relative links would compound. */}
                <Link to="/versusconnect/nearby" style={{ color: 'inherit' }}>Nearby</Link>
                <Link to="/versusconnect/host" style={{ color: 'inherit' }}>Host</Link>
                <Link to="/versusconnect/mine" style={{ color: 'inherit' }}>Mine</Link>
                <Link to="/versusconnect/friends" style={{ color: 'inherit' }}>Friends</Link>
                <Link to="/versusconnect/profile" style={{ color: 'inherit' }}>Profile</Link>
              </Box>
            </Toolbar>
          </AppBar>
          <Box sx={{ pt: 3 }}>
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
          </Box>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
