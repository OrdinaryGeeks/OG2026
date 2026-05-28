import { createTheme } from '@mui/material/styles';

/**
 * Budget section MUI theme. Mounted inside <BudgetShell> via <ThemeProvider>
 * + <CssBaseline> per architecture doc §2.2 — never at the app root, so
 * plain-CSS sections (Arcade, PriceProof) don't inherit MUI's body resets.
 *
 * Conservative defaults. If the monorepo standardizes on a shared theme
 * later (e.g. `og-mui-theme`), swap this for a re-export.
 */
export const budgetTheme = createTheme({
  palette: {
    mode: 'light',
    primary:   { main: '#2e7d32' },  // green — savings / income positive
    secondary: { main: '#1565c0' },  // blue — accents
    error:     { main: '#c62828' },
    warning:   { main: '#ef6c00' },
    success:   { main: '#2e7d32' },
    info:      { main: '#0277bd' },
    background: {
      default: '#f7f8fa',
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
