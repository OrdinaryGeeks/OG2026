import { Link, Navigate, Route, Routes } from 'react-router-dom';
import { AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider, Toolbar, Typography, createTheme } from '@mui/material';
import { VendorDirectoryPage } from './pages/VendorDirectoryPage';
import { VendorProfilePage } from './pages/VendorProfilePage';
import { BookingFlowPage } from './pages/BookingFlowPage';
import { MyBookingsPage } from './pages/MyBookingsPage';
import { VendorCalendarPage } from './pages/VendorCalendarPage';
import { VendorSchedulePage } from './pages/VendorSchedulePage';

const atelierTheme = createTheme({
  palette: { primary: { main: '#5d4037' }, secondary: { main: '#c2956b' } },
  shape: { borderRadius: 8 },
});

export function AtelierShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={atelierTheme}>
        <CssBaseline />
        <AppBar position="static" color="default" elevation={0}>
          <Toolbar variant="dense">
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexGrow: 1 }}>
              <img
                src="/images/atelier.png"
                alt="Atelier"
                style={{ height: 32, width: 'auto', display: 'block' }}
              />
              <Typography variant="h6">Atelier</Typography>
            </Box>
            <Box display="flex" gap={2}>
              {/* Absolute paths: React Router 7 resolves relative `to`
                  against the current URL, so e.g. clicking "Vendors" from
                  /atelier/vendors would compound to /atelier/vendors/vendors. */}
              <Link to="/atelier/vendors" style={{ color: 'inherit' }}>Vendors</Link>
              <Link to="/atelier/me/bookings" style={{ color: 'inherit' }}>My bookings</Link>
              <Link to="/atelier/vendor/calendar" style={{ color: 'inherit' }}>Vendor calendar</Link>
              <Link to="/atelier/vendor/schedule" style={{ color: 'inherit' }}>Vendor schedule</Link>
            </Box>
          </Toolbar>
        </AppBar>
        <Container sx={{ pt: 3 }}>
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
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
