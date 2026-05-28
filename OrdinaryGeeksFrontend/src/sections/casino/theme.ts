import { createTheme } from '@mui/material/styles';

/**
 * Casino section MUI theme. Mounted inside <CasinoShell> via <ThemeProvider>
 * + <CssBaseline> per architecture doc §2.2 — never at the app root, so
 * plain-CSS sections don't inherit MUI's body resets.
 *
 * Dark felt + gold accent for the casino-table vibe.
 */
export const casinoTheme = createTheme({
  palette: {
    mode: 'dark',
    primary:   { main: '#c9a227' },  // gold — chips / accents
    secondary: { main: '#1b5e20' },  // felt green
    error:     { main: '#ef5350' },  // losses
    success:   { main: '#66bb6a' },  // wins
    background: {
      default: '#0e1411',
      paper:   '#16201a',
    },
  },
  shape: { borderRadius: 10 },
  typography: {
    fontFamily: [
      '-apple-system', 'BlinkMacSystemFont', '"Segoe UI"', 'Roboto',
      '"Helvetica Neue"', 'Arial', 'sans-serif',
    ].join(','),
    h4: { fontWeight: 700 },
    h5: { fontWeight: 700 },
    h6: { fontWeight: 700 },
  },
  components: {
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: { root: { textTransform: 'none' } },
    },
    MuiPaper: {
      defaultProps: { elevation: 0 },
      styleOverrides: { root: { border: '1px solid #243029' } },
    },
    MuiAppBar: {
      defaultProps: { elevation: 0, color: 'default' },
    },
  },
});
