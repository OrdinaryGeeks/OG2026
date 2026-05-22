import { useEffect } from 'react';
import { Link, Navigate, Route, Routes } from 'react-router-dom';
import {
  AppBar, Box, Container, CssBaseline, StyledEngineProvider, ThemeProvider, Toolbar,
  Typography, createTheme,
} from '@mui/material';
import { useAuthStore } from '@/auth/authStore';
import { useWardrobeStore } from './store';
import { ClothingPage } from './pages/ClothingPage';
import { CataloguesPage } from './pages/CataloguesPage';
import { TagsPage } from './pages/TagsPage';
import { MirrorPage } from './pages/MirrorPage';
import { OutfitsPage } from './pages/OutfitsPage';
import { CloudPhotosPage } from './pages/CloudPhotosPage';

// Reuses Atelier's MUI palette so the two booking/wardrobe sections share a look.
const wardrobeTheme = createTheme({
  palette: {
    primary: { main: '#5d4037' },
    secondary: { main: '#c2956b' },
  },
  shape: { borderRadius: 8 },
});

export function WardrobeShell() {
  const userId = useAuthStore((s) => s.user?.id);
  const loadWardrobe = useWardrobeStore((s) => s.load);

  useEffect(() => {
    if (userId) loadWardrobe(userId);
  }, [userId, loadWardrobe]);

  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={wardrobeTheme}>
        <CssBaseline />
        <AppBar position="static" color="default" elevation={0}>
          <Toolbar variant="dense">
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexGrow: 1 }}>
              <img
                src="/images/wardrobestyleyourself.png"
                alt="Wardrobe"
                style={{ height: 32, width: 'auto', display: 'block' }}
              />
              <Typography variant="h6">Wardrobe</Typography>
            </Box>
            <Box display="flex" gap={2}>
              <Link to="clothing" style={{ color: 'inherit' }}>Clothing</Link>
              <Link to="catalogues" style={{ color: 'inherit' }}>Catalogues</Link>
              <Link to="tags" style={{ color: 'inherit' }}>Tags</Link>
              <Link to="mirror" style={{ color: 'inherit' }}>Mirror</Link>
              <Link to="outfits" style={{ color: 'inherit' }}>Outfits</Link>
              <Link to="cloud" style={{ color: 'inherit' }}>Cloud Photos</Link>
            </Box>
          </Toolbar>
        </AppBar>
        <Container sx={{ pt: 3, pb: 6 }}>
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
        </Container>
      </ThemeProvider>
    </StyledEngineProvider>
  );
}
