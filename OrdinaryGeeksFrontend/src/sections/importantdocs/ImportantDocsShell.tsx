import { Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider, Toolbar,
  Typography, createTheme,
} from '@mui/material';
import { AppLockGate } from './AppLock';
import { DocumentsListPage } from './pages/DocumentsListPage';
import { UploadDocumentPage } from './pages/UploadDocumentPage';
import { ViewDocumentPage } from './pages/ViewDocumentPage';
import { SettingsPage } from './pages/SettingsPage';

const idtTheme = createTheme({
  palette: {
    primary: { main: '#4F46E5' },
    secondary: { main: '#0EA5E9' },
  },
  shape: { borderRadius: 10 },
});

export function ImportantDocsShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={idtTheme}>
        <CssBaseline />
        <AppBar position="static" color="default" elevation={0}>
          <Toolbar variant="dense">
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <img
                src="/images/importantDocTracker.png"
                alt="Important Documents"
                style={{ height: 32, width: 'auto', display: 'block' }}
              />
              <Typography variant="h6">Important Documents</Typography>
            </Box>
          </Toolbar>
        </AppBar>
        <Container maxWidth="md" sx={{ pt: 3, pb: 6 }}>
          <AppLockGate>
            <Routes>
              <Route index element={<DocumentsListPage />} />
              <Route path="upload" element={<UploadDocumentPage />} />
              <Route path="settings" element={<SettingsPage />} />
              <Route path=":id" element={<ViewDocumentPage />} />
              <Route path="*" element={<Navigate to="." replace />} />
            </Routes>
          </AppLockGate>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
