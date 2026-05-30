import { Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider,
  Toolbar, Typography,
} from '@mui/material';
import ShieldIcon from '@mui/icons-material/Shield';
import { useAuthStore } from '@/auth/authStore';
import { createSectionTheme } from '@shared/theme/sectionTheme';
import { AdminUsersPage } from './AdminUsersPage';

const adminTheme = createSectionTheme({
  primary: '#94a3b8',
  secondary: '#ef4444',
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
        <Container maxWidth="lg" className="og-section-frame" sx={{ pb: 6 }}>
          <AppBar>
            <Toolbar variant="dense" sx={{ gap: 1.25 }}>
              <ShieldIcon fontSize="small" />
              <Typography variant="h6" sx={{ fontWeight: 700 }}>Platform Admin</Typography>
            </Toolbar>
          </AppBar>
          <Box sx={{ pt: 3 }}>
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
          </Box>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
