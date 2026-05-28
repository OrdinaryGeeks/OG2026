import { Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider,
  ThemeProvider, Toolbar, Typography, createTheme,
} from '@mui/material';
import ShieldIcon from '@mui/icons-material/Shield';
import { useAuthStore } from '@/auth/authStore';
import { AdminUsersPage } from './AdminUsersPage';

const adminTheme = createTheme({
  palette: {
    primary: { main: '#1f2937' },
    secondary: { main: '#dc2626' },
  },
  shape: { borderRadius: 8 },
});

/**
 * Platform admin section. Only renders for users with the Admin role —
 * non-admins land on a 403-style message rather than seeing the empty
 * shell so the section is obviously locked.
 */
export function AdminShell() {
  const user = useAuthStore((s) => s.user);
  const isAdmin = user?.roles?.includes('Admin') ?? false;

  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={adminTheme}>
        <CssBaseline />
        <AppBar position="static" color="default" elevation={0}>
          <Toolbar variant="dense">
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <ShieldIcon fontSize="small" />
              <Typography variant="h6">Platform Admin</Typography>
            </Box>
          </Toolbar>
        </AppBar>
        <Container maxWidth="lg" sx={{ pt: 0, pb: 6 }}>
          {!isAdmin ? (
            <Box sx={{ p: 6, textAlign: 'center' }}>
              <Typography variant="h5" gutterBottom>
                Admins only
              </Typography>
              <Typography color="text.secondary">
                Your account doesn't have the Admin role.
              </Typography>
            </Box>
          ) : (
            <Routes>
              <Route index element={<Navigate to="users" replace />} />
              <Route path="users" element={<AdminUsersPage />} />
              <Route path="*" element={<Navigate to="users" replace />} />
            </Routes>
          )}
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
