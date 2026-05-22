import { Link, Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider, Toolbar,
  Typography, createTheme,
} from '@mui/material';
import { ProgressPhotosPage } from './pages/ProgressPhotosPage';

const transformTheme = createTheme({
  palette: {
    primary: { main: '#1f6feb' },
    secondary: { main: '#fb7185' },
  },
  shape: { borderRadius: 8 },
});

export function TransformShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={transformTheme}>
        <CssBaseline />
        <AppBar position="static" color="default" elevation={0}>
          <Toolbar variant="dense">
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexGrow: 1 }}>
              <Typography variant="h6">Transformative Workout Life</Typography>
            </Box>
            <Box display="flex" gap={2}>
              <Link to="photos" style={{ color: 'inherit' }}>Progress Photos</Link>
            </Box>
          </Toolbar>
        </AppBar>
        <Container sx={{ pt: 3, pb: 6 }}>
          <Routes>
            <Route index element={<Navigate to="photos" replace />} />
            <Route path="photos" element={<ProgressPhotosPage />} />
            <Route path="*" element={<Navigate to="photos" replace />} />
          </Routes>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
