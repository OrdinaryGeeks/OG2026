import { Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider,
  Toolbar, Typography,
} from '@mui/material';
import { createSectionTheme } from '@shared/theme/sectionTheme';
import { AppLockGate } from './AppLock';
import { DocumentsListPage } from './pages/DocumentsListPage';
import { UploadDocumentPage } from './pages/UploadDocumentPage';
import { ViewDocumentPage } from './pages/ViewDocumentPage';
import { SettingsPage } from './pages/SettingsPage';

const idtTheme = createSectionTheme({
  primary: '#6366f1',
  secondary: '#0EA5E9',
});

export function ImportantDocsShell() {
  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={idtTheme}>
        <CssBaseline />
        <Container maxWidth="md" className="og-section-frame" sx={{ pb: 6 }}>
          <AppBar>
            <Toolbar variant="dense" sx={{ gap: 1.25 }}>
              <img
                src="/images/importantDocTracker.png"
                alt="Important Documents"
                style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
              />
              <Typography variant="h6" sx={{ fontWeight: 700 }}>Important Documents</Typography>
            </Toolbar>
          </AppBar>
          <Box sx={{ pt: 3 }}>
            <AppLockGate>
              <Routes>
                <Route index element={<DocumentsListPage />} />
                <Route path="upload" element={<UploadDocumentPage />} />
                <Route path="settings" element={<SettingsPage />} />
                <Route path=":id" element={<ViewDocumentPage />} />
                <Route path="*" element={<Navigate to="." replace />} />
              </Routes>
            </AppLockGate>
          </Box>
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
