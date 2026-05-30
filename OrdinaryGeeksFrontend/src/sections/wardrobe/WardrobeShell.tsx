import { useEffect, useState } from 'react';
import { Link, Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Alert, Box, Button, CircularProgress, Container, CssBaseline,
  Snackbar, StyledEngineProvider, ThemeProvider, Toolbar, Tooltip, Typography,
} from '@mui/material';
import CloudDownloadIcon from '@mui/icons-material/CloudDownload';
import { useAuthStore } from '@/auth/authStore';
import { createSectionTheme } from '@shared/theme/sectionTheme';
import { useWardrobeStore } from './store';
import { ClothingPage } from './pages/ClothingPage';
import { CataloguesPage } from './pages/CataloguesPage';
import { TagsPage } from './pages/TagsPage';
import { MirrorPage } from './pages/MirrorPage';
import { OutfitsPage } from './pages/OutfitsPage';
import { CloudPhotosPage } from './pages/CloudPhotosPage';

const wardrobeTheme = createSectionTheme({
  primary: '#c2956b',
  secondary: '#f97316',
});

export function WardrobeShell() {
  const userId = useAuthStore((s) => s.user?.id);
  const loadWardrobe = useWardrobeStore((s) => s.load);
  const loadFromCloud = useWardrobeStore((s) => s.loadFromCloud);
  const cloudLoading = useWardrobeStore((s) => s.cloudLoading);
  const [snack, setSnack] = useState<{
    severity: 'success' | 'error' | 'info';
    text: string;
  } | null>(null);

  useEffect(() => {
    if (userId) loadWardrobe(userId);
  }, [userId, loadWardrobe]);

  async function handleLoadFromCloud() {
    try {
      const r = await loadFromCloud();
      if (r.clothing === 0 && r.outfits === 0 && r.tags === 0) {
        setSnack({
          severity: 'info',
          text: 'No wardrobe uploaded yet — push from the phone first.',
        });
      } else {
        setSnack({
          severity: 'success',
          text: `Loaded ${r.clothing} items, ${r.outfits} outfits, `
            + `${r.tags} tags from your phone.`,
        });
      }
    } catch (e) {
      const msg = e instanceof Error ? e.message : String(e);
      setSnack({ severity: 'error', text: `Failed to load: ${msg}` });
    }
  }

  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={wardrobeTheme}>
        <CssBaseline />
        <Container maxWidth="lg" className="og-section-frame" sx={{ pb: 6 }}>
          <AppBar>
            <Toolbar variant="dense" sx={{ gap: 2, flexWrap: 'wrap' }}>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25, flexGrow: 1 }}>
                <img
                  src="/images/wardrobestyleyourself.png"
                  alt="Wardrobe"
                  style={{ height: 34, width: 'auto', display: 'block', borderRadius: 6 }}
                />
                <Typography variant="h6" sx={{ fontWeight: 700 }}>Wardrobe</Typography>
              </Box>
              <Box display="flex" gap={1.5} alignItems="center" sx={{ flexWrap: 'wrap' }}>
                {/* Absolute paths: React Router 7 resolves relative `to`
                    against the current URL — relative links would compound. */}
                <Link to="/wardrobe/clothing" style={{ color: 'inherit' }}>Clothing</Link>
                <Link to="/wardrobe/catalogues" style={{ color: 'inherit' }}>Catalogues</Link>
                <Link to="/wardrobe/tags" style={{ color: 'inherit' }}>Tags</Link>
                <Link to="/wardrobe/mirror" style={{ color: 'inherit' }}>Mirror</Link>
                <Link to="/wardrobe/outfits" style={{ color: 'inherit' }}>Outfits</Link>
                <Link to="/wardrobe/cloud" style={{ color: 'inherit' }}>Cloud Photos</Link>
                <Tooltip
                  title="Pull the latest wardrobe your phone uploaded. Replaces what's in this browser."
                  arrow
                >
                  <span>
                    <Button
                      size="small"
                      color="inherit"
                      variant="outlined"
                      startIcon={cloudLoading
                        ? <CircularProgress size={14} color="inherit" />
                        : <CloudDownloadIcon fontSize="small" />}
                      onClick={handleLoadFromCloud}
                      disabled={cloudLoading}
                    >
                      From cloud
                    </Button>
                  </span>
                </Tooltip>
              </Box>
            </Toolbar>
          </AppBar>
          <Box sx={{ pt: 3 }}>
            <Routes>
              <Route index element={<Navigate to="clothing" replace />} />
              <Route path="clothing" element={<ClothingPage />} />
              <Route path="catalogues" element={<CataloguesPage />} />
              <Route path="tags" element={<TagsPage />} />
              <Route path="mirror" element={<MirrorPage />} />
              <Route path="outfits" element={<OutfitsPage />} />
              <Route path="cloud" element={<CloudPhotosPage />} />
              <Route path="*" element={<Navigate to="clothing" replace />} />
            </Routes>
          </Box>
        </Container>
        <Snackbar
          open={!!snack}
          autoHideDuration={6000}
          onClose={() => setSnack(null)}
          anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
        >
          <Alert
            severity={snack?.severity ?? 'info'}
            onClose={() => setSnack(null)}
            sx={{ width: '100%' }}
          >
            {snack?.text}
          </Alert>
        </Snackbar>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
