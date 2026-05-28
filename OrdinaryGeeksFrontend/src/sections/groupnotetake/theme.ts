import { createTheme } from '@mui/material/styles';

// Section-local MUI theme. Mounted INSIDE the shell (not at the app root)
// per ARCHITECTURE §2.2 so the plain-CSS sections don't inherit MUI's
// body resets.
export const groupNoteTakeTheme = createTheme({
  palette: {
    mode: 'light',
    primary:   { main: '#3949ab' }, // indigo — notebook-feel
    secondary: { main: '#ef6c00' }, // amber-orange for alerts
  },
  typography: {
    fontFamily:
      '-apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif',
  },
});
