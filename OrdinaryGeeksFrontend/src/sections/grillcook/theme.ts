import { createTheme } from '@mui/material/styles';

/**
 * GrillCook section theme. Mounted inside <GrillCookShell> via <ThemeProvider>
 * + <CssBaseline> per architecture doc §2.2 — never at the app root.
 *
 * Warm palette: smoky charcoal primary, ember orange accent.
 */
export const grillCookTheme = createTheme({
  palette: {
    mode: 'light',
    primary:   { main: '#3e2723' },   // dark roasted brown — charcoal
    secondary: { main: '#e65100' },   // ember orange
    error:     { main: '#c62828' },
    warning:   { main: '#ef6c00' },
    success:   { main: '#2e7d32' },
    info:      { main: '#0277bd' },
    background: {
      default: '#fafafa',
      paper:   '#ffffff',
    },
  },
  shape: { borderRadius: 8 },
  typography: {
    fontFamily: [
      '-apple-system', 'BlinkMacSystemFont', '"Segoe UI"', 'Roboto',
      '"Helvetica Neue"', 'Arial', 'sans-serif',
    ].join(','),
    h4: { fontWeight: 600 },
    h5: { fontWeight: 600 },
    h6: { fontWeight: 600 },
  },
  components: {
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: { root: { textTransform: 'none' } },
    },
    MuiPaper: {
      defaultProps: { elevation: 0 },
      styleOverrides: { root: { border: '1px solid #e6e8eb' } },
    },
    MuiAppBar: {
      defaultProps: { elevation: 0, color: 'default' },
    },
  },
});
