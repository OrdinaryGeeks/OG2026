import { Link, Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider,
  Toolbar, Typography,
} from '@mui/material';
import { createSectionTheme } from '@shared/theme/sectionTheme';
import { VendorDirectoryPage } from './pages/VendorDirectoryPage';
import { VendorProfilePage } from './pages/VendorProfilePage';
import { BookingFlowPage } from './pages/BookingFlowPage';
import { MyBookingsPage } from './pages/MyBookingsPage';
import { VendorCalendarPage } from './pages/VendorCalendarPage';
import { VendorSchedulePage } from './pages/VendorSchedulePage';

const atelierTheme = createSectionTheme({
  primary: '#c2956b',
  secondary: '#f4a261',
});

export function AtelierShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={atelierTheme}>
        <CssBaseline />
        <Container maxWidth="lg" className="og-section-frame" sx={{ pb: 6 }}>
          <AppBar>
            <Toolbar variant="dense" sx={{ gap: 2, flexWrap: 'wrap' }}>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25, flexGrow: 1 }}>
                <img
                  src="/images/atelier.png"
                  alt="Atelier"
                  style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
                />
                <Typography variant="h6" sx={{ fontWeight: 700 }}>Atelier</Typography>
              </Box>
              <Box display="flex" gap={1.5} sx={{ flexWrap: 'wrap' }}>
                {/* Absolute paths: React Router 7 resolves relative `to`
                    against the current URL — relative links would compound. */}
                <Link to="/atelier/vendors" style={{ color: 'inherit' }}>Vendors</Link>
                <Link to="/atelier/me/bookings" style={{ color: 'inherit' }}>My bookings</Link>
                <Link to="/atelier/vendor/calendar" style={{ color: 'inherit' }}>Vendor calendar</Link>
                <Link to="/atelier/vendor/schedule" style={{ color: 'inherit' }}>Vendor schedule</Link>
              </Box>
            </Toolbar>
          </AppBar>
          <Box sx={{ pt: 3 }}>
            <Routes>
              <Route index element={<Navigate to="vendors" replace />} />
              <Route path="vendors" element={<VendorDirectoryPage />} />
              <Route path="vendors/:handle" element={<VendorProfilePage />} />
              <Route path="vendors/:handle/book" element={<BookingFlowPage />} />
              <Route path="me/bookings" element={<MyBookingsPage />} />
              <Route path="vendor/calendar" element={<VendorCalendarPage />} />
              <Route path="vendor/schedule" element={<VendorSchedulePage />} />
              <Route path="*" element={<Navigate to="vendors" replace />} />
            </Routes>
          </Box>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
